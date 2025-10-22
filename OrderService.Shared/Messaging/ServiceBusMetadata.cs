namespace OrderService.Shared.Messaging;

public static class ServiceBusMetadata
{
    public const string EventTypeOrderCreated = "OrderCreated";
    public const string CorrelationIdProperty = "CorrelationId";
    public const string EventTypeProperty = "EventType";
}
