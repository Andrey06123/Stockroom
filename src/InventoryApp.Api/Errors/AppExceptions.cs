namespace InventoryApp.Api.Errors;

public abstract class AppException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public class NotFoundException(string message) : AppException(StatusCodes.Status404NotFound, message);

public class ConflictException(string message) : AppException(StatusCodes.Status409Conflict, message);
