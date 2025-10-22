using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderService.Infrastructure.Persistence;
using OrderService.Shared.Messaging;
using OrderService.Shared.Orders;

namespace OrderService.Worker;

public class OrderProcessingWorker : BackgroundService
{
    private readonly ServiceBusProcessor _processor;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OrderProcessingWorker> _logger;

    public OrderProcessingWorker(ServiceBusClient client, IConfiguration configuration, IServiceScopeFactory scopeFactory, ILogger<OrderProcessingWorker> logger)
    {
        var queueName = configuration["ServiceBus:QueueName"]
            ?? throw new InvalidOperationException("ServiceBus:QueueName não configurado.");

        _processor = client.CreateProcessor(queueName, new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = 2
        });

        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        _processor.ProcessMessageAsync += HandleMessageAsync;
        _processor.ProcessErrorAsync += HandleErrorAsync;
        await _processor.StartProcessingAsync(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await _processor.StopProcessingAsync(cancellationToken);
        await _processor.CloseAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.CompletedTask;

    private async Task HandleMessageAsync(ProcessMessageEventArgs args)
    {
        var cancellationToken = args.CancellationToken;

        try
        {
            var payload = args.Message.Body.ToObjectFromJson<OrderCreatedEvent>();
            _logger.LogInformation("Processando pedido {OrderId} a partir da fila", payload.OrderId);

            await using var scope = _scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

            var order = await dbContext.Orders
                .Include(o => o.History)
                .FirstOrDefaultAsync(o => o.Id == payload.OrderId, cancellationToken);

            if (order is null)
            {
                _logger.LogWarning("Pedido {OrderId} não encontrado. Mensagem será concluída para evitar reprocessamento infinito.", payload.OrderId);
                await args.CompleteMessageAsync(args.Message, cancellationToken);
                return;
            }

            if (order.Status == OrderStatus.Completed)
            {
                _logger.LogInformation("Pedido {OrderId} já finalizado. Nenhuma ação tomada.", order.Id);
                await args.CompleteMessageAsync(args.Message, cancellationToken);
                return;
            }

            if (order.Status == OrderStatus.Pending)
            {
                var processingHistory = order.SetProcessing("Processamento iniciado");
                if (processingHistory is not null)
                {
                    dbContext.Entry(processingHistory).State = EntityState.Added;
                }

                await dbContext.SaveChangesAsync(cancellationToken);
            }

            // Aguarda processamento assíncrono simulado
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);

            var completedHistory = order.SetCompleted("Processamento concluído");
            if (completedHistory is not null)
            {
                dbContext.Entry(completedHistory).State = EntityState.Added;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            await args.CompleteMessageAsync(args.Message, cancellationToken);
            _logger.LogInformation("Pedido {OrderId} finalizado.", order.Id);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Falha ao desserializar mensagem do Service Bus. Mensagem será enviada para dead-letter.");
            await args.DeadLetterMessageAsync(args.Message, deadLetterReason: "InvalidPayload", deadLetterErrorDescription: ex.Message, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar mensagem. Mensagem será abandonada para reprocessamento.");
            await args.AbandonMessageAsync(args.Message, cancellationToken: cancellationToken);
        }
    }

    private Task HandleErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "Erro no processamento do Service Bus. Entidade: {EntityPath}", args.EntityPath);
        return Task.CompletedTask;
    }

}
