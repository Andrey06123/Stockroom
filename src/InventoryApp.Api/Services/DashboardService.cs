using InventoryApp.Api.Data;
using InventoryApp.Api.Dtos;
using InventoryApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Api.Services;

public class DashboardService(AppDbContext db)
{
    public async Task<DashboardDto> GetAsync()
    {
        var today = DateTime.UtcNow.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var totalProducts = await db.Products.CountAsync();
        var lowStock = await db.Products.CountAsync(p => p.StockQuantity <= p.LowStockThreshold);
        var ordersToday = await db.Orders.CountAsync(o => o.CreatedAt >= today);

        // Only orders that were actually paid count as revenue
        var revenue = await db.OrderItems
            .Where(i => i.Order.CreatedAt >= monthStart
                && (i.Order.Status == OrderStatus.Paid || i.Order.Status == OrderStatus.Shipped))
            .SumAsync(i => i.Quantity * i.UnitPrice);

        return new DashboardDto(totalProducts, lowStock, ordersToday, revenue);
    }
}
