using InventoryApp.Api.Dtos;
using InventoryApp.Api.Models;
using InventoryApp.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApp.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController(OrderService orders) : ControllerBase
{
    [HttpGet]
    public Task<List<OrderSummaryDto>> GetAll(OrderStatus? status) => orders.GetAllAsync(status);

    [HttpGet("{id:int}")]
    public Task<OrderDto> Get(int id) => orders.GetAsync(id);

    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderRequest request)
    {
        var order = await orders.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    [HttpPatch("{id:int}/status")]
    public Task<OrderDto> ChangeStatus(int id, UpdateOrderStatusRequest request) =>
        orders.ChangeStatusAsync(id, request.Status!.Value);
}
