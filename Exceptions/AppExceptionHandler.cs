using Microsoft.AspNetCore.Diagnostics;

namespace HospitalApi.Exceptions;

// Middleware obsługujące wyjątki rzucane z serwisu.
// Dzięki temu kontroler nie musi owijać kodu w try/catch.
public class AppExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is NotFoundException notFoundEx)
        {
            httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
            httpContext.Response.ContentType = "application/json";

            await httpContext.Response.WriteAsJsonAsync(
                new { message = notFoundEx.Message },
                cancellationToken);

            return true;
        }

        // Inne wyjątki — pozwalamy domyślnemu handlerowi je obsłużyć
        return false;
    }
}
