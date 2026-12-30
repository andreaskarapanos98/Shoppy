using NotificationService.Messaging;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);

var connectionFactory = new ConnectionFactory
{
    HostName = builder.Configuration["RabbitMq:Host"]!,
    UserName = builder.Configuration["RabbitMq:Username"]!,
    Password = builder.Configuration["RabbitMq:Password"]!
};

var rabbitMqConnection = await connectionFactory.CreateConnectionAsync();
builder.Services.AddSingleton(rabbitMqConnection);
builder.Services.AddHostedService<OrderStatusChangedConsumer>();

var app = builder.Build();

app.Run();