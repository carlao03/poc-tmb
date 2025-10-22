namespace OrderService.Shared.Orders;

public class Order
{
    public Guid Id { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string Product { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public OrderStatus Status { get; private set; } = OrderStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; private set; }
    public ICollection<OrderStatusHistory> History { get; private set; } = new List<OrderStatusHistory>();

    public OrderStatusHistory? SetPending(string? notes = null)
    {
        return TransitionTo(OrderStatus.Pending, notes, allowSameStatus: History.Count == 0);
    }

    public OrderStatusHistory? SetProcessing(string? notes = null)
    {
        return TransitionTo(OrderStatus.Processing, notes);
    }

    public OrderStatusHistory? SetCompleted(string? notes = null)
    {
        return TransitionTo(OrderStatus.Completed, notes);
    }

    private OrderStatusHistory? TransitionTo(OrderStatus status, string? notes = null, bool allowSameStatus = false)
    {
        var now = DateTimeOffset.UtcNow;

        if (Status == status)
        {
            if (!allowSameStatus)
            {
                return null;
            }

            UpdatedAt = CreatedAt;
            var historyEntry = new OrderStatusHistory
            {
                OrderId = Id,
                Order = this,
                Status = status,
                ChangedAt = CreatedAt,
                Notes = notes
            };
            History.Add(historyEntry);
            return historyEntry;
        }

        if (!IsValidTransition(status))
        {
            throw new InvalidOperationException($"Transição inválida de {Status} para {status}.");
        }

        Status = status;
        UpdatedAt = now;
        var newHistoryEntry = new OrderStatusHistory
        {
            OrderId = Id,
            Order = this,
            Status = status,
            ChangedAt = UpdatedAt.Value,
            Notes = notes
        };
        History.Add(newHistoryEntry);
        return newHistoryEntry;
    }

    private bool IsValidTransition(OrderStatus next)
    {
        return (Status, next) switch
        {
            (OrderStatus.Pending, OrderStatus.Processing) => true,
            (OrderStatus.Processing, OrderStatus.Completed) => true,
            (OrderStatus.Pending, OrderStatus.Pending) => true,
            (OrderStatus.Processing, OrderStatus.Processing) => true,
            (OrderStatus.Completed, OrderStatus.Completed) => true,
            _ => false
        };
    }
}
