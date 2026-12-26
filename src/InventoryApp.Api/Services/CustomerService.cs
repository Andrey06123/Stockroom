using InventoryApp.Api.Data;
using InventoryApp.Api.Dtos;
using InventoryApp.Api.Errors;
using InventoryApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Api.Services;

public class CustomerService(AppDbContext db)
{
    public Task<List<CustomerDto>> GetAllAsync() =>
        db.Customers
            .OrderBy(c => c.Name).ThenBy(c => c.Id)
            .Select(c => new CustomerDto(c.Id, c.Name, c.Email, c.Orders.Count))
            .ToListAsync();

    public async Task<CustomerDto> CreateAsync(CreateCustomerRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Customers.AnyAsync(c => c.Email == email))
            throw new ConflictException($"A customer with email '{email}' already exists.");

        var customer = new Customer { Name = request.Name.Trim(), Email = email };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return new CustomerDto(customer.Id, customer.Name, customer.Email, 0);
    }
}
