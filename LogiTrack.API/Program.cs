using LogiTrack.Core.Abstractions;
using LogiTrack.DataAccess;
using LogiTrack.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("LogiTrack")
    ?? throw new InvalidOperationException("Missing connection string 'LogiTrack'.");

builder.Services.AddDbContext<LogiTrackDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<IInventoryItemRepository, InventoryItemRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddControllers();

var app = builder.Build();
app.MapControllers();
app.Run();
