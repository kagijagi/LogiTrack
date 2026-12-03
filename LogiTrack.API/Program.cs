using LogiTrack.API.Auth;
using LogiTrack.API.Caching;
using LogiTrack.Application.Services;
using LogiTrack.Core.Abstractions;
using LogiTrack.DataAccess;
using LogiTrack.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args); // Create a new instance of the WebApplicationBuilder class, which is used to configure and build the web application.

// Get the connection string for the LogiTrack database from the configuration settings. If the connection string is not found, throw an InvalidOperationException.
var connectionString = builder.Configuration.GetConnectionString("LogiTrack")
    ?? throw new InvalidOperationException("Missing connection string 'LogiTrack'.");

// Register the LogiTrackDbContext with the dependency injection container, using SQLite as the database provider and the specified connection string.
builder.Services.AddDbContext<LogiTrackDbContext>(options => options.UseSqlite(connectionString));

// Register the repository and service interfaces with their corresponding implementations in the dependency injection container.
builder.Services.AddScoped<IInventoryItemRepository, InventoryItemRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IOrdersService, OrdersService>();

// Add controllers to the application, which will handle incoming HTTP requests and return responses.
builder.Services.AddControllers();

// Register the ReadCacheKeys class as a singleton service in the dependency injection container, and add an in-memory cache to the application.
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ReadCacheKeys>();

builder.AddLogiTrackIdentity(); // same as "IdentityConfiguration.AddLogiTrackIdentity(builder);"

// Add Swagger/OpenAPI support to the application, including security definitions for JWT Bearer authentication and an operation filter to allow anonymous access to certain endpoints.
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", doc)] = []
    });
    
    options.OperationFilter<AllowAnonymousOperationFilter>();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
