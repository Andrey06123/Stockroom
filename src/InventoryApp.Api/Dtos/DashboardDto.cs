namespace InventoryApp.Api.Dtos;

public record DashboardDto(
    int TotalProducts,
    int LowStockItems,
    int OrdersToday,
    decimal RevenueThisMonth);
