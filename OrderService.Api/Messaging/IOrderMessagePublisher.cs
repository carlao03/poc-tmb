using OrderService.Shared.Orders;

namespace OrderService.Api.Messaging;

public interface IOrderMessagePublisher
{
    Task PublishCreatedAsync(Order order, CancellationToken cancellationToken);
}
