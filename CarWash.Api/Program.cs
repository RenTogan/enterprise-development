using CarWash.Api.Infrastructure;
using CarWash.Api.Messaging;
using CarWash.Application.Interfaces;
using CarWash.Application.Services;
using CarWash.Contracts.Messaging;
using CarWash.Infrastructure.PostgreSQL;
using CarWash.ServiceDefaults;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using Scalar.AspNetCore;
using System.Text;
using System.Text.Json.Serialization;

Console.OutputEncoding = Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ApiExceptionFilter>();
})
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Автомойка API";
        document.Info.Description = "Лабораторная работа №4. PostgreSQL, RabbitMQ и .NET Aspire.";
        return Task.CompletedTask;
    });
});

builder.AddNpgsqlDbContext<CarWashDbContext>("carwashdb");
builder.Services.AddScoped<ICarWashDbContext>(sp => sp.GetRequiredService<CarWashDbContext>());

builder.Services.AddScoped<IClientService, ClientService>();
builder.Services.AddScoped<ICarService, CarService>();
builder.Services.AddScoped<IWashServiceService, WashServiceService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();

var rabbitConnectionString = builder.Configuration.GetConnectionString("rabbitmq")
    ?? throw new InvalidOperationException("Строка подключения 'rabbitmq' не найдена");

var address = new Uri(rabbitConnectionString);
var factory = new ConnectionFactory { Uri = address };

builder.Services.AddMassTransit(bus =>
{
    bus.AddConsumer<OrderConsumer>();
    bus.AddConsumer<OrderReferencesConsumer>();

    bus.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(address, host =>
        {
            host.Username(factory.UserName);
            host.Password(factory.Password);
        });

        cfg.ReceiveEndpoint(OrderQueue.Name, endpoint =>
        {
            endpoint.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(2)));
            endpoint.ConfigureConsumer<OrderConsumer>(context);
            endpoint.ConfigureConsumer<OrderReferencesConsumer>(context);
        });
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CarWashDbContext>();
    await db.Database.MigrateAsync();
}

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.MapGet("/", () => Results.Redirect("/scalar")).ExcludeFromDescription();
}

app.MapControllers();

app.Run();