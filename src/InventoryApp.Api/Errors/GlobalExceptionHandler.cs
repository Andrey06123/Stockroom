using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InventoryApp.Api.Errors;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, message) = Map(exception);

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception");

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ErrorResponse(status, message), cancellationToken);
        return true;
    }

    private static (int, string) Map(Exception exception) => exception switch
    {
        AppException e => (e.StatusCode, e.Message),

        DbUpdateConcurrencyException =>
            (StatusCodes.Status409Conflict, "This record was changed by someone else. Reload and try again."),

        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
            (StatusCodes.Status409Conflict, "A record with the same value already exists."),

        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } =>
            (StatusCodes.Status409Conflict, "This record is used by, or refers to, another record."),

        _ => (StatusCodes.Status500InternalServerError, "Something went wrong.")
    };
}
