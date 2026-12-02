using CarWash.Generator;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;

var builder = Host.CreateApplicationBuilder(args);

var rabbitConnectionString = builder.Configuration.GetConnectionString("rabbitmq")
    ?? throw new InvalidOperationException("Строка подключения 'rabbitmq' не найдена");

var address = new Uri(rabbitConnectionString);
var factory = new ConnectionFactory { Uri = address };

builder.Services.AddMassTransit(bus =>
{
    bus.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(address, host =>
        {
            host.Username(factory.UserName);
            host.Password(factory.Password);
        });
    });
});

builder.Services.AddHostedService<OrderGenerator>();

await builder.Build().RunAsync();