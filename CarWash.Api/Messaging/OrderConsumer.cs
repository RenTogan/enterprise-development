using CarWash.Application.Interfaces;
using CarWash.Contracts.Dtos;
using CarWash.Infrastructure.PostgreSQL;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.ComponentModel.DataAnnotations;

namespace CarWash.Api.Messaging;

/// <summary>
/// Принимает заказ из очереди и сохраняет его в БД
/// </summary>
public class OrderConsumer(
    IOrderService orderService,
    CarWashDbContext db,
    ILogger<OrderConsumer> logger) : IConsumer<OrderRequest>
{
    public async Task Consume(ConsumeContext<OrderRequest> context)
    {
        var order = context.Message;
        Validator.ValidateObject(order, new ValidationContext(order), validateAllProperties: true);

        var messageId = context.MessageId
            ?? throw new ValidationException("У сообщения отсутствует MessageId");

        var token = context.CancellationToken;
        var strategy = db.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();

            await using var transaction = await db.Database.BeginTransactionAsync(token);

            var receipt = new ReceivedOrder { MessageId = messageId };
            db.ReceivedOrders.Add(receipt);

            try
            {
                await db.SaveChangesAsync(token);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                db.Entry(receipt).State = EntityState.Detached;
                logger.LogWarning("Повторное сообщение {MessageId} пропущено", messageId);
                return;
            }

            var created = await orderService.CreateAsync(order);
            await transaction.CommitAsync(token);

            logger.LogInformation("Создан заказ {OrderId} из очереди (MessageId: {MessageId})", created.Id, messageId);
        });
    }
}