namespace InventoryApp.Api.Errors;

public record ErrorResponse(int Status, string Message, IDictionary<string, string[]>? Errors = null);
