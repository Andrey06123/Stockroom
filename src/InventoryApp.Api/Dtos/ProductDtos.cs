using System.ComponentModel.DataAnnotations;

namespace InventoryApp.Api.Dtos;

public record ProductDto(
    int Id,
    string Name,
    string Sku,
    string Category,
    decimal Price,
    int StockQuantity,
    int LowStockThreshold,
    bool IsLowStock,
    uint Version);

public class CreateProductRequest
{
    [Required, StringLength(200)]
    public string Name { get; set; } = "";

    [Required, StringLength(50)]
    public string Sku { get; set; } = "";

    [Required, StringLength(100)]
    public string Category { get; set; } = "";

    [Required, Range(0, 1_000_000)]
    public decimal? Price { get; set; }

    [Required, Range(0, 1_000_000)]
    public int? StockQuantity { get; set; }

    [Required, Range(0, 1_000_000)]
    public int? LowStockThreshold { get; set; }
}

public class UpdateProductRequest : CreateProductRequest
{
    // The version the client loaded, so an old form cannot overwrite newer stock
    [Required]
    public uint? Version { get; set; }
}

public class ProductFilter
{
    public string? Search { get; set; }
    public string? Category { get; set; }
    public bool LowStock { get; set; }
}
