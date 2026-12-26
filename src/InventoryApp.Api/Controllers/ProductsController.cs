using InventoryApp.Api.Dtos;
using InventoryApp.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApp.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(ProductService products) : ControllerBase
{
    [HttpGet]
    public Task<List<ProductDto>> GetAll([FromQuery] ProductFilter filter) => products.GetAllAsync(filter);

    [HttpGet("categories")]
    public Task<List<string>> GetCategories() => products.GetCategoriesAsync();

    [HttpGet("{id:int}")]
    public Task<ProductDto> Get(int id) => products.GetAsync(id);

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(CreateProductRequest request)
    {
        var product = await products.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = product.Id }, product);
    }

    [HttpPut("{id:int}")]
    public Task<ProductDto> Update(int id, UpdateProductRequest request) => products.UpdateAsync(id, request);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await products.DeleteAsync(id);
        return NoContent();
    }
}
