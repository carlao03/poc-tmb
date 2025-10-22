namespace OrderService.Shared.Messaging;

public record OrderCreatedEvent(
    Guid OrderId,
    string ClientName,
    string Product,
    decimal Amount,
    DateTimeOffset CreatedAt
);
