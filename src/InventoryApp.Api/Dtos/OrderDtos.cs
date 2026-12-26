using System.ComponentModel.DataAnnotations;
using InventoryApp.Api.Models;

namespace InventoryApp.Api.Dtos;

public record OrderSummaryDto(
    int Id,
    string CustomerName,
    OrderStatus Status,
    DateTime CreatedAt,
    int ItemCount,
    decimal Total);

public record OrderDto(
    int Id,
    int CustomerId,
    string CustomerName,
    OrderStatus Status,
    DateTime CreatedAt,
    decimal Total,
    List<OrderItemDto> Items);

public record OrderItemDto(
    int ProductId,
    string ProductName,
    string Sku,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public class CreateOrderRequest : IValidatableObject
{
    [Required]
    public int? CustomerId { get; set; }

    [Required, MinLength(1, ErrorMessage = "Add at least one product."), MaxLength(100)]
    public List<OrderItemRequest> Items { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Items.Any(i => i is null))
            yield return new ValidationResult("Order lines cannot be null.", [nameof(Items)]);
    }
}

public class OrderItemRequest
{
    [Required]
    public int? ProductId { get; set; }

    [Required, Range(1, 10_000)]
    public int? Quantity { get; set; }
}

public class UpdateOrderStatusRequest
{
    [Required]
    public OrderStatus? Status { get; set; }
}
