using System.ComponentModel.DataAnnotations;

namespace InventoryApp.Api.Dtos;

public record CustomerDto(int Id, string Name, string Email, int OrderCount);

public class CreateCustomerRequest
{
    [Required, StringLength(200)]
    public string Name { get; set; } = "";

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = "";
}
