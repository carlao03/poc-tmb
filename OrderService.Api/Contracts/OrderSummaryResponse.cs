using OrderService.Shared.Orders;

namespace OrderService.Api.Contracts;

public record OrderSummaryResponse(
    Guid Id,
    string ClientName,
    string Product,
    decimal Amount,
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
