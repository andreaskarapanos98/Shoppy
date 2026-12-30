using NotificationService.Messaging;
using RabbitMQ.Client;
using Microsoft.EntityFrameworkCore;
using NotificationService.Data;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("NotificationDb");
builder.Services.AddDbContext<NotificationDbContext>(options => options.UseNpgsql(connectionString));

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