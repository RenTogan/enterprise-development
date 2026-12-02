using CarWash.Contracts.Messaging;
using CarWash.Infrastructure.PostgreSQL;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Api.Messaging;

/// <summary>
/// Отправляет генератору актуальные Id клиентов, машин и услуг
/// </summary>
public class OrderReferencesConsumer(CarWashDbContext db) : IConsumer<GetOrderReferences>
{
    public async Task Consume(ConsumeContext<GetOrderReferences> context)
    {
        var token = context.CancellationToken;

        var clientIds = await db.Clients.Select(c => c.Id).ToArrayAsync(token);
        var carIds = await db.Cars.Select(c => c.Id).ToArrayAsync(token);
        var serviceIds = await db.Services.Select(s => s.Id).ToArrayAsync(token);

        await context.RespondAsync(new OrderReferences(clientIds, carIds, serviceIds));
    }
}