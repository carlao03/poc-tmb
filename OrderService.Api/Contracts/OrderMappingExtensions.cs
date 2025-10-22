using OrderService.Shared.Orders;
using System.Linq;

namespace OrderService.Api.Contracts;

public static class OrderMappingExtensions
{
    public static OrderSummaryResponse ToSummary(this Order order) => new(
        order.Id,
        order.ClientName,
        order.Product,
        order.Amount,
        order.Status,
        order.CreatedAt,
        order.UpdatedAt);

    public static OrderDetailsResponse ToDetails(this Order order) => new(
        order.Id,
        order.ClientName,
        order.Product,
        order.Amount,
        order.Status,
        order.CreatedAt,
        order.UpdatedAt,
        order.History
            .OrderByDescending(h => h.ChangedAt)
            .Select(h => new OrderStatusHistoryResponse(h.Status, h.ChangedAt, h.Notes))
            .ToArray());
}
