using System.Linq.Expressions;
using InventoryApp.Api.Data;
using InventoryApp.Api.Dtos;
using InventoryApp.Api.Errors;
using InventoryApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Api.Services;

public class ProductService(AppDbContext db)
{
    private static readonly Expression<Func<Product, ProductDto>> ToDto = p => new ProductDto(
        p.Id, p.Name, p.Sku, p.Category, p.Price, p.StockQuantity, p.LowStockThreshold,
        p.StockQuantity <= p.LowStockThreshold, p.RowVersion);

    public Task<List<ProductDto>> GetAllAsync(ProductFilter filter)
    {
        var query = db.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term) || p.Sku.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(filter.Category))
            query = query.Where(p => p.Category == filter.Category);

        if (filter.LowStock)
            query = query.Where(p => p.StockQuantity <= p.LowStockThreshold);

        return query.OrderBy(p => p.Name).ThenBy(p => p.Id).Select(ToDto).ToListAsync();
    }

    public Task<List<string>> GetCategoriesAsync() =>
        db.Products.Select(p => p.Category).Distinct().OrderBy(c => c).ToListAsync();

    public async Task<ProductDto> GetAsync(int id) =>
        await db.Products.AsNoTracking().Where(p => p.Id == id).Select(ToDto).FirstOrDefaultAsync()
        ?? throw new NotFoundException($"Product {id} was not found.");

    public async Task<ProductDto> CreateAsync(CreateProductRequest request)
    {
        var product = new Product();
        await ApplyAsync(product, request);

        db.Products.Add(product);
        await db.SaveChangesAsync();
        return await GetAsync(product.Id);
    }

    public async Task<ProductDto> UpdateAsync(int id, UpdateProductRequest request)
    {
        var product = await FindAsync(id);
        db.Entry(product).Property(p => p.RowVersion).OriginalValue = request.Version!.Value;

        await ApplyAsync(product, request);
        await db.SaveChangesAsync();
        return await GetAsync(id);
    }

    public async Task DeleteAsync(int id)
    {
        var product = await FindAsync(id);

        if (await db.OrderItems.AnyAsync(i => i.ProductId == id))
            throw new ConflictException($"'{product.Name}' cannot be deleted because it is used in orders.");

        db.Products.Remove(product);
        await db.SaveChangesAsync();
    }

    private async Task<Product> FindAsync(int id) =>
        await db.Products.FindAsync(id) ?? throw new NotFoundException($"Product {id} was not found.");

    private async Task ApplyAsync(Product product, CreateProductRequest request)
    {
        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(p => p.Sku == sku && p.Id != product.Id))
            throw new ConflictException($"SKU '{sku}' is already used by another product.");

        product.Name = request.Name.Trim();
        product.Sku = sku;
        product.Category = request.Category.Trim();
        product.Price = Math.Round(request.Price!.Value, 2, MidpointRounding.AwayFromZero);
        product.StockQuantity = request.StockQuantity!.Value;
        product.LowStockThreshold = request.LowStockThreshold!.Value;
    }
}
