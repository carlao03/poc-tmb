using OrderService.Shared.Orders;

namespace OrderService.Api.Messaging;

public class NullOrderMessagePublisher(ILogger<NullOrderMessagePublisher> logger) : IOrderMessagePublisher
{
    public Task PublishCreatedAsync(Order order, CancellationToken cancellationToken)
    {
        logger.LogWarning("Service Bus não configurado. Evento do pedido {OrderId} ignorado.", order.Id);
        return Task.CompletedTask;
    }
}
