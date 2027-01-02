using InventoryService.Data;
using Microsoft.EntityFrameworkCore;
using InventoryService.Messaging;
using InventoryService.Services;
using RabbitMQ.Client;
using Shoppy.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("InventoryDb");
builder.Services.AddDbContext<InventoryDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddScoped<StockService>();

var connectionFactory = new ConnectionFactory
{
    HostName = builder.Configuration["RabbitMq:Host"]!,
    UserName = builder.Configuration["RabbitMq:Username"]!,
    Password = builder.Configuration["RabbitMq:Password"]!
};

var rabbitMqConnection = await connectionFactory.CreateConnectionAsync();
builder.Services.AddSingleton(rabbitMqConnection);
builder.Services.AddSingleton<EventPublisher>();
builder.Services.AddHostedService<OrderCreatedConsumer>();
builder.Services.AddHostedService<PaymentFailedConsumer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();