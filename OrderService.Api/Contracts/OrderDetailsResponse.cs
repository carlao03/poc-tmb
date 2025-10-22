using OrderService.Shared.Orders;

namespace OrderService.Api.Contracts;

public record OrderDetailsResponse(
    Guid Id,
    string ClientName,
    string Product,
    decimal Amount,
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    IReadOnlyCollection<OrderStatusHistoryResponse> History
);

public record OrderStatusHistoryResponse(
    OrderStatus Status,
    DateTimeOffset ChangedAt,
    string? Notes
);
