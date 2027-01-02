using PaymentService.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using PaymentService.Messaging;
using PaymentService.Services;
using RabbitMQ.Client;
using Shoppy.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("PaymentDb");
builder.Services.AddDbContext<PaymentDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddScoped<PaymentProcessor>();

var connectionFactory = new ConnectionFactory
{
    HostName = builder.Configuration["RabbitMq:Host"]!,
    UserName = builder.Configuration["RabbitMq:Username"]!,
    Password = builder.Configuration["RabbitMq:Password"]!
};

var rabbitMqConnection = await connectionFactory.CreateConnectionAsync();
builder.Services.AddSingleton(rabbitMqConnection);
builder.Services.AddSingleton<EventPublisher>();
builder.Services.AddHostedService<InventoryReservedConsumer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();
