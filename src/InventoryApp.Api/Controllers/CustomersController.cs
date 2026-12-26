using InventoryApp.Api.Dtos;
using InventoryApp.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApp.Api.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController(CustomerService customers) : ControllerBase
{
    [HttpGet]
    public Task<List<CustomerDto>> GetAll() => customers.GetAllAsync();

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> Create(CreateCustomerRequest request)
    {
        var customer = await customers.CreateAsync(request);
        return StatusCode(StatusCodes.Status201Created, customer);
    }
}
