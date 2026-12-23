using OrderService.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using OrderService.Clients;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("OrderDb");
builder.Services.AddDbContext<OrderDbContext>(options => options.UseNpgsql(connectionString));

var inventoryUrl = builder.Configuration["InventoryUrl"]!;
builder.Services.AddHttpClient<InventoryClient>(client => client.BaseAddress = new Uri(inventoryUrl));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();
