using Bogus;
using CarWash.Contracts.Dtos;
using CarWash.Contracts.Messaging;
using MassTransit;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CarWash.Generator;

/// <summary>
/// Фоновый сервис, который генерирует заказы и отправляет их в RabbitMQ
/// </summary>
public class OrderGenerator(IBus bus, ILogger<OrderGenerator> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var faker = new Faker();
        var queueUri = new Uri($"queue:{OrderQueue.Name}");
        var client = bus.CreateRequestClient<GetOrderReferences>(queueUri);

        OrderRequest? pendingOrder = null;
        var messageId = Guid.Empty;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (pendingOrder is null)
                {
                    var response = await client.GetResponse<OrderReferences>(
                        new GetOrderReferences(),
                        stoppingToken);

                    pendingOrder = CreateRandomOrder(faker, response.Message);
                    messageId = Guid.NewGuid();
                }

                var endpoint = await bus.GetSendEndpoint(queueUri);
                await endpoint.Send(pendingOrder, ctx => ctx.MessageId = messageId, stoppingToken);

                logger.LogInformation(
                    "Отправлен заказ {MessageId} для машины {CarId} в бокс {BoxNumber}",
                    messageId,
                    pendingOrder.CarId,
                    pendingOrder.BoxNumber);

                pendingOrder = null;
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Не удалось сгенерировать или отправить заказ, повтор через 5 секунд");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    /// <summary>
    /// Собирает случайный заказ из существующих Id
    /// </summary>
    private static OrderRequest CreateRandomOrder(Faker faker, OrderReferences references)
    {
        if (references.ClientIds.Length == 0 ||
            references.CarIds.Length == 0 ||
            references.ServiceIds.Length == 0)
        {
            throw new InvalidOperationException("В базе нет клиентов, машин или услуг для создания заказа");
        }

        return new OrderRequest
        {
            ClientId = faker.PickRandom(references.ClientIds),
            CarId = faker.PickRandom(references.CarIds),
            ServiceId = faker.PickRandom(references.ServiceIds),
            StartTime = faker.Date.RecentOffset(7).ToUniversalTime(),
            BoxNumber = faker.Random.Int(1, 5)
        };
    }
}