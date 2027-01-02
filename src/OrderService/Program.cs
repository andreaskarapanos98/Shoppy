using OrderService.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using OrderService.Messaging;
using RabbitMQ.Client;
using Shoppy.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("OrderDb");
builder.Services.AddDbContext<OrderDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddHostedService<OrderStatusConsumer>();
builder.Services.AddHostedService<OutboxSender>();

var connectionFactory = new ConnectionFactory
{
    HostName = builder.Configuration["RabbitMq:Host"]!,
    UserName = builder.Configuration["RabbitMq:Username"]!,
    Password = builder.Configuration["RabbitMq:Password"]!
};

var rabbitMqConnection = await connectionFactory.CreateConnectionAsync();
builder.Services.AddSingleton(rabbitMqConnection);
builder.Services.AddSingleton<EventPublisher>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();
