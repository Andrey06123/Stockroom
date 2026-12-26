using InventoryApp.Api.Dtos;
using InventoryApp.Api.Errors;
using InventoryApp.Api.Models;
using InventoryApp.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Tests;

public class OrderServiceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task Create_reduces_stock()
    {
        var product = await AddProductAsync(stock: 10);

        var order = await CreateOrderAsync(await AddCustomerAsync(), (product.Id, 3));

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(7, await GetStockAsync(product.Id));
    }

    [Fact]
    public async Task Create_with_not_enough_stock_names_the_product_and_saves_nothing()
    {
        var customerId = await AddCustomerAsync();
        var available = await AddProductAsync(stock: 10);
        var missing = await AddProductAsync(stock: 1);

        var error = await Assert.ThrowsAsync<ConflictException>(
            () => CreateOrderAsync(customerId, (available.Id, 2), (missing.Id, 5)));

        Assert.Contains(missing.Name, error.Message);
        Assert.Equal(10, await GetStockAsync(available.Id));
        Assert.Equal(1, await GetStockAsync(missing.Id));
        Assert.Equal(0, await CountOrdersAsync(customerId));
    }

    [Fact]
    public async Task Cancel_puts_the_stock_back()
    {
        var product = await AddProductAsync(stock: 10);
        var order = await CreateOrderAsync(await AddCustomerAsync(), (product.Id, 4));

        var cancelled = await ChangeStatusAsync(order.Id, OrderStatus.Cancelled);

        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.Equal(10, await GetStockAsync(product.Id));
    }

    [Fact]
    public async Task Shipped_order_cannot_be_cancelled()
    {
        var product = await AddProductAsync(stock: 10);
        var order = await CreateOrderAsync(await AddCustomerAsync(), (product.Id, 4));
        await ChangeStatusAsync(order.Id, OrderStatus.Paid);
        await ChangeStatusAsync(order.Id, OrderStatus.Shipped);

        await Assert.ThrowsAsync<ConflictException>(() => ChangeStatusAsync(order.Id, OrderStatus.Cancelled));

        await using var db = database.CreateContext();
        Assert.Equal(OrderStatus.Shipped, (await new OrderService(db).GetAsync(order.Id)).Status);
        Assert.Equal(6, await GetStockAsync(product.Id));
    }

    [Fact]
    public async Task Two_orders_for_the_last_item_cannot_both_succeed()
    {
        var customerId = await AddCustomerAsync();
        var product = await AddProductAsync(stock: 1);

        // The second request has already read stock = 1 when the first one saves
        await using var secondDb = database.CreateContext();
        await secondDb.Products.SingleAsync(p => p.Id == product.Id);

        await CreateOrderAsync(customerId, (product.Id, 1));
        var error = await Assert.ThrowsAsync<ConflictException>(
            () => new OrderService(secondDb).CreateAsync(NewOrder(customerId, (product.Id, 1))));

        Assert.Contains("just changed", error.Message);
        Assert.Equal(0, await GetStockAsync(product.Id));
        Assert.Equal(1, await CountOrdersAsync(customerId));
    }

    [Fact]
    public async Task Price_change_does_not_affect_old_orders()
    {
        var product = await AddProductAsync(stock: 10, price: 20);
        var order = await CreateOrderAsync(await AddCustomerAsync(), (product.Id, 2));

        await using var db = database.CreateContext();
        await db.Products.Where(p => p.Id == product.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, 99));

        Assert.Equal(40, (await new OrderService(db).GetAsync(order.Id)).Total);
    }

    // Every helper uses a new DbContext, like separate HTTP requests

    private async Task<Product> AddProductAsync(int stock, decimal price = 10)
    {
        var code = Guid.NewGuid().ToString("N");
        var product = new Product
        {
            Name = $"Product {code}",
            Sku = code,
            Category = "Test",
            Price = price,
            StockQuantity = stock
        };

        await using var db = database.CreateContext();
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }

    private async Task<int> AddCustomerAsync()
    {
        var customer = new Customer { Name = "Test Customer", Email = $"{Guid.NewGuid():N}@example.com" };

        await using var db = database.CreateContext();
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return customer.Id;
    }

    private async Task<OrderDto> CreateOrderAsync(int customerId, params (int ProductId, int Quantity)[] lines)
    {
        await using var db = database.CreateContext();
        return await new OrderService(db).CreateAsync(NewOrder(customerId, lines));
    }

    private async Task<OrderDto> ChangeStatusAsync(int orderId, OrderStatus status)
    {
        await using var db = database.CreateContext();
        return await new OrderService(db).ChangeStatusAsync(orderId, status);
    }

    private async Task<int> GetStockAsync(int productId)
    {
        await using var db = database.CreateContext();
        return await db.Products.Where(p => p.Id == productId).Select(p => p.StockQuantity).SingleAsync();
    }

    private async Task<int> CountOrdersAsync(int customerId)
    {
        await using var db = database.CreateContext();
        return await db.Orders.CountAsync(o => o.CustomerId == customerId);
    }

    private static CreateOrderRequest NewOrder(int customerId, params (int ProductId, int Quantity)[] lines) => new()
    {
        CustomerId = customerId,
        Items = lines.Select(l => new OrderItemRequest { ProductId = l.ProductId, Quantity = l.Quantity }).ToList()
    };
}
