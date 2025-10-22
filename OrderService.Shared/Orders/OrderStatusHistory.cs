namespace OrderService.Shared.Orders;

public class OrderStatusHistory
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public OrderStatus Status { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
    public string? Notes { get; set; }

    public Order? Order { get; set; }
}
