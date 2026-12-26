namespace InventoryApp.Api.Models;

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public DateTime CreatedAt { get; set; }

    public List<OrderItem> Items { get; set; } = [];

    // Stops two status changes (e.g. ship and cancel) from both succeeding
    public uint RowVersion { get; set; }
}
