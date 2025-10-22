using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderService.Infrastructure.Persistence;
using OrderService.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOrderPersistence(builder.Configuration);
RegisterServiceBus(builder.Services, builder.Configuration);

builder.Services.AddHostedService<OrderProcessingWorker>();

var host = builder.Build();

await using (var scope = host.Services.CreateAsyncScope())
{
	var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
	await dbContext.Database.MigrateAsync();
}

await host.RunAsync();

static void RegisterServiceBus(IServiceCollection services, IConfiguration configuration)
{
	var connectionString = configuration.GetConnectionString("ServiceBus") ?? configuration["ServiceBus:ConnectionString"];

	if (string.IsNullOrWhiteSpace(connectionString))
	{
		throw new InvalidOperationException("Connection string do Service Bus não configurada para o worker.");
	}

	services.AddSingleton(_ => new ServiceBusClient(connectionString));
}
