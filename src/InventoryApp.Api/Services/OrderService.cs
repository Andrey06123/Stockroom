using InventoryApp.Api.Data;
using InventoryApp.Api.Dtos;
using InventoryApp.Api.Errors;
using InventoryApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Api.Services;

public class OrderService(AppDbContext db)
{
    public Task<List<OrderSummaryDto>> GetAllAsync(OrderStatus? status)
    {
        var query = db.Orders.AsNoTracking();

        if (status is not null)
            query = query.Where(o => o.Status == status);

        return query
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            .Select(o => new OrderSummaryDto(
                o.Id, o.Customer.Name, o.Status, o.CreatedAt,
                o.Items.Sum(i => i.Quantity),
                o.Items.Sum(i => i.Quantity * i.UnitPrice)))
            .ToListAsync();
    }

    public async Task<OrderDto> GetAsync(int id)
    {
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id)
            ?? throw new NotFoundException($"Order {id} was not found.");

        var items = order.Items
            .OrderBy(i => i.Id)
            .Select(i => new OrderItemDto(
                i.ProductId, i.Product.Name, i.Product.Sku, i.Quantity, i.UnitPrice, i.Quantity * i.UnitPrice))
            .ToList();

        return new OrderDto(order.Id, order.CustomerId, order.Customer.Name, order.Status,
            order.CreatedAt, items.Sum(i => i.LineTotal), items);
    }

    public async Task<OrderDto> CreateAsync(CreateOrderRequest request)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == request.CustomerId))
            throw new NotFoundException($"Customer {request.CustomerId} was not found.");

        // The same product can be sent on two lines, so add the quantities together
        var quantities = request.Items
            .GroupBy(i => i.ProductId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity!.Value));

        var products = await db.Products
            .Where(p => quantities.Keys.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        var order = new Order { CustomerId = request.CustomerId!.Value, CreatedAt = DateTime.UtcNow };

        foreach (var (productId, quantity) in quantities)
        {
            if (!products.TryGetValue(productId, out var product))
                throw new NotFoundException($"Product {productId} was not found.");

            if (product.StockQuantity < quantity)
                throw new ConflictException(
                    $"Not enough stock for '{product.Name}': requested {quantity}, available {product.StockQuantity}.");

            product.StockQuantity -= quantity;
            order.Items.Add(new OrderItem
            {
                ProductId = productId,
                Quantity = quantity,
                UnitPrice = product.Price
            });
        }

        db.Orders.Add(order);
        await SaveAsync();
        return await GetAsync(order.Id);
    }

    public async Task<OrderDto> ChangeStatusAsync(int id, OrderStatus newStatus)
    {
        var order = await db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id)
            ?? throw new NotFoundException($"Order {id} was not found.");

        if (!CanChange(order.Status, newStatus))
            throw new ConflictException(order.Status == newStatus
                ? $"Order {id} is already {newStatus}."
                : $"Order {id} is {order.Status} and cannot be changed to {newStatus}.");

        order.Status = newStatus;

        if (newStatus == OrderStatus.Cancelled)
        {
            foreach (var item in order.Items)
                item.Product.StockQuantity += item.Quantity;
        }

        await SaveAsync();
        return await GetAsync(id);
    }

    private static bool CanChange(OrderStatus from, OrderStatus to) => (from, to) switch
    {
        (OrderStatus.Pending, OrderStatus.Paid) => true,
        (OrderStatus.Pending, OrderStatus.Cancelled) => true,
        (OrderStatus.Paid, OrderStatus.Shipped) => true,
        (OrderStatus.Paid, OrderStatus.Cancelled) => true,
        _ => false
    };

    // One SaveChanges call is one transaction: the order and the stock are saved together or not at all
    private async Task SaveAsync()
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            var product = ex.Entries.Select(e => e.Entity).OfType<Product>().FirstOrDefault();
            throw new ConflictException(product is null
                ? "This order was just changed by someone else. Reload and try again."
                : $"The stock of '{product.Name}' was just changed by another request. Please try again.");
        }
    }
}
