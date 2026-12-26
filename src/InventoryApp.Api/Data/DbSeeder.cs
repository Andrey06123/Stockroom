using InventoryApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Customers.AnyAsync())
            return;

        Product[] products =
        [
            NewProduct("Wireless Mouse", "MOU-001", "Accessories", 24.90m, 48, 10),
            NewProduct("Mechanical Keyboard", "KEY-001", "Accessories", 89.00m, 22, 8),
            NewProduct("USB-C Hub 7-in-1", "HUB-001", "Accessories", 39.50m, 4, 10),
            NewProduct("Laptop Stand", "STA-001", "Accessories", 32.00m, 30, 5),
            NewProduct("27\" Monitor", "MON-027", "Displays", 229.00m, 12, 4),
            NewProduct("34\" Ultrawide Monitor", "MON-034", "Displays", 449.00m, 2, 3),
            NewProduct("Portable Monitor 15\"", "MON-015", "Displays", 159.00m, 9, 3),
            NewProduct("Noise Cancelling Headphones", "AUD-001", "Audio", 199.00m, 15, 5),
            NewProduct("Bluetooth Speaker", "AUD-002", "Audio", 59.90m, 26, 6),
            NewProduct("USB Microphone", "AUD-003", "Audio", 79.00m, 0, 4),
            NewProduct("1TB NVMe SSD", "SSD-1TB", "Storage", 84.90m, 40, 10),
            NewProduct("2TB External Drive", "HDD-2TB", "Storage", 74.50m, 18, 6),
            NewProduct("128GB Flash Drive", "USB-128", "Storage", 14.90m, 75, 20),
            NewProduct("Wi-Fi 6 Router", "NET-001", "Networking", 119.00m, 5, 5),
            NewProduct("Ethernet Cable 5m", "NET-002", "Networking", 8.90m, 120, 25)
        ];

        Customer[] customers =
        [
            new() { Name = "Emma Wilson", Email = "emma.wilson@example.com" },
            new() { Name = "Daniel Schmidt", Email = "daniel.schmidt@example.com" },
            new() { Name = "Sofia Rossi", Email = "sofia.rossi@example.com" },
            new() { Name = "Lucas Martin", Email = "lucas.martin@example.com" },
            new() { Name = "Maya Patel", Email = "maya.patel@example.com" }
        ];

        // Stock numbers above are what is left after these orders
        var now = DateTime.UtcNow;
        Order[] orders =
        [
            NewOrder(customers[0], OrderStatus.Shipped, now.AddDays(-35), (products[4], 2), (products[0], 2)),
            NewOrder(customers[1], OrderStatus.Shipped, now.AddDays(-6), (products[7], 1), (products[10], 2)),
            NewOrder(customers[2], OrderStatus.Cancelled, now.AddDays(-3), (products[5], 1)),
            NewOrder(customers[3], OrderStatus.Paid, now.AddDays(-1), (products[1], 1), (products[3], 1)),
            NewOrder(customers[4], OrderStatus.Paid, now, (products[13], 1), (products[14], 4)),
            NewOrder(customers[0], OrderStatus.Pending, now, (products[12], 5))
        ];

        db.AddRange(products);
        db.AddRange(customers);
        db.AddRange(orders);
        await db.SaveChangesAsync();
    }

    private static Product NewProduct(
        string name, string sku, string category, decimal price, int stock, int threshold) => new()
    {
        Name = name,
        Sku = sku,
        Category = category,
        Price = price,
        StockQuantity = stock,
        LowStockThreshold = threshold
    };

    private static Order NewOrder(
        Customer customer, OrderStatus status, DateTime createdAt, params (Product Product, int Quantity)[] lines) => new()
    {
        Customer = customer,
        Status = status,
        CreatedAt = createdAt,
        Items = lines
            .Select(l => new OrderItem { Product = l.Product, Quantity = l.Quantity, UnitPrice = l.Product.Price })
            .ToList()
    };
}
