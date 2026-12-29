namespace GymManagement.Api.Common;

public static class ErrorHandler
{
    /// <summary>The one try/catch around every endpoint: logs the error and returns a message that is safe to show.</summary>
    public static async ValueTask<object?> Handle(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        try
        {
            return await next(context);
        }
        catch (Exception e) when (!http.RequestAborted.IsCancellationRequested)
        {
            http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(ErrorHandler))
                .LogError(e, "{Method} {Path} failed", http.Request.Method, http.Request.Path);
            return Results.Problem("Something went wrong. Try again.", statusCode: 500);
        }
    }
}
