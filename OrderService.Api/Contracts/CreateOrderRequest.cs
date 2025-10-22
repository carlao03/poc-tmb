using System.ComponentModel.DataAnnotations;

namespace OrderService.Api.Contracts;

public record CreateOrderRequest(
    [property: Required, MaxLength(120)] string ClientName,
    [property: Required, MaxLength(200)] string Product,
    [property: Range(typeof(decimal), "0.01", "999999999")] decimal Amount
);
