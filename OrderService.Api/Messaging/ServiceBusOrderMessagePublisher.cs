using System.Text.Json;
using Azure.Messaging.ServiceBus;
using OrderService.Shared.Messaging;
using OrderService.Shared.Orders;

namespace OrderService.Api.Messaging;

public class ServiceBusOrderMessagePublisher(ServiceBusClient client, IConfiguration configuration, ILogger<ServiceBusOrderMessagePublisher> logger) : IOrderMessagePublisher
{
    private readonly string _queueName = configuration["ServiceBus:QueueName"]
        ?? throw new InvalidOperationException("ServiceBus:QueueName não configurado.");

    public async Task PublishCreatedAsync(Order order, CancellationToken cancellationToken)
    {
        var payload = new OrderCreatedEvent(order.Id, order.ClientName, order.Product, order.Amount, order.CreatedAt);
        await using var sender = client.CreateSender(_queueName);

        var message = new ServiceBusMessage(BinaryData.FromBytes(JsonSerializer.SerializeToUtf8Bytes(payload)))
        {
            CorrelationId = order.Id.ToString()
        };

        message.ApplicationProperties[ServiceBusMetadata.EventTypeProperty] = ServiceBusMetadata.EventTypeOrderCreated;
        message.ApplicationProperties[ServiceBusMetadata.CorrelationIdProperty] = order.Id.ToString();

        logger.LogInformation("Publicando OrderCreated para {OrderId}", order.Id);
        await sender.SendMessageAsync(message, cancellationToken);
    }
}
