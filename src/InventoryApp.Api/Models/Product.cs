namespace InventoryApp.Api.Models;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Sku { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int LowStockThreshold { get; set; }

    // Mapped to the PostgreSQL xmin column, changes on every update
    public uint RowVersion { get; set; }
}
