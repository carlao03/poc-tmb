using Azure.Messaging.ServiceBus;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OrderService.Api.Contracts;
using OrderService.Api.Messaging;
using OrderService.Infrastructure.Persistence;
using OrderService.Shared.Orders;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(
                  "http://localhost:5173",
                  "http://127.0.0.1:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddOrderPersistence(builder.Configuration);

RegisterMessaging(builder.Services, builder.Configuration);

var healthChecks = builder.Services.AddHealthChecks();

var dbConnection = builder.Configuration.GetConnectionString("Orders");
if (!string.IsNullOrWhiteSpace(dbConnection))
{
    healthChecks.AddNpgSql(dbConnection!, name: "postgres");
}

var (serviceBusConnection, queueName) = ResolveServiceBusConfig(builder.Configuration);
if (!string.IsNullOrWhiteSpace(serviceBusConnection) && !string.IsNullOrWhiteSpace(queueName))
{
    healthChecks.AddAzureServiceBusQueue(
        serviceBusConnection!,
        queueName!,
        name: "servicebus",
        failureStatus: HealthStatus.Degraded,
        tags: new[] { "ready" });
}

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    await dbContext.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();

app.UseCors();

var orders = app.MapGroup("/orders");
orders.MapPost("/", async Task<IResult> (
    CreateOrderRequest request,
    OrderDbContext dbContext,
    IOrderMessagePublisher publisher,
    CancellationToken cancellationToken) =>
{
    if (request is null)
    {
        return Results.BadRequest();
    }

    var validationResults = new List<ValidationResult>();
    if (!Validator.TryValidateObject(request, new ValidationContext(request), validationResults, true))
    {
        var errors = validationResults
            .SelectMany(result => result.MemberNames.DefaultIfEmpty(string.Empty)
                .Select(member => (member, message: result.ErrorMessage ?? "Valor inválido.")))
            .GroupBy(x => x.member, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => string.IsNullOrWhiteSpace(g.Key) ? string.Empty : g.Key,
                g => g.Select(x => x.message).Distinct().ToArray(),
                StringComparer.OrdinalIgnoreCase);

        return Results.ValidationProblem(errors);
    }

    var order = new Order
    {
        Id = Guid.NewGuid(),
        ClientName = request.ClientName.Trim(),
        Product = request.Product.Trim(),
        Amount = request.Amount,
        CreatedAt = DateTimeOffset.UtcNow
    };

    order.SetPending("Pedido criado");

    await dbContext.Orders.AddAsync(order, cancellationToken);
    await dbContext.SaveChangesAsync(cancellationToken);

    await publisher.PublishCreatedAsync(order, cancellationToken);

    return Results.Created($"/orders/{order.Id}", order.ToDetails());
})
.WithName("CreateOrder")
.WithOpenApi();

orders.MapGet("/", async Task<IResult> (OrderDbContext dbContext, CancellationToken cancellationToken) =>
{
    var orders = await dbContext.Orders
        .AsNoTracking()
        .OrderByDescending(o => o.CreatedAt)
        .ToListAsync(cancellationToken);

    return Results.Ok(orders.Select(o => o.ToSummary()));
})
.WithName("ListOrders")
.WithOpenApi();

orders.MapGet("/{id:guid}", async Task<IResult> (Guid id, OrderDbContext dbContext, CancellationToken cancellationToken) =>
{
    var order = await dbContext.Orders
        .AsNoTracking()
        .Include(o => o.History)
        .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    if (order is null)
    {
        return Results.NotFound();
    }

    return Results.Ok(order.ToDetails());
})
.WithName("GetOrderById")
.WithOpenApi();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = WriteHealthResponse
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = WriteHealthResponse
});

app.Run();

static void RegisterMessaging(IServiceCollection services, IConfiguration configuration)
{
    var (connectionString, _) = ResolveServiceBusConfig(configuration);

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        services.AddSingleton<IOrderMessagePublisher, NullOrderMessagePublisher>();
        return;
    }

    services.AddSingleton(_ => new ServiceBusClient(connectionString));
    services.AddSingleton<IOrderMessagePublisher, ServiceBusOrderMessagePublisher>();
}

static (string? ConnectionString, string? QueueName) ResolveServiceBusConfig(IConfiguration configuration)
{
    var connectionString = configuration.GetConnectionString("ServiceBus") ?? configuration["ServiceBus:ConnectionString"];
    var queueName = configuration["ServiceBus:QueueName"];
    return (connectionString, queueName);
}

static Task WriteHealthResponse(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json";

    var payload = JsonSerializer.Serialize(new
    {
        status = report.Status.ToString(),
        checks = report.Entries.Select(e => new
        {
            name = e.Key,
            status = e.Value.Status.ToString(),
            description = e.Value.Description,
            duration = e.Value.Duration.TotalMilliseconds
        })
    });

    return context.Response.WriteAsync(payload);
}
