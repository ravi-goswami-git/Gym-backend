using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GymManagement.Api.Filters;

/// <summary>The one try/catch around every controller: logs the error and returns a message that is safe to show.</summary>
public class ErrorFilter(ILogger<ErrorFilter> logger) : IAsyncExceptionFilter
{
    public async Task OnExceptionAsync(ExceptionContext context)
    {
        var http = context.HttpContext;
        if (http.RequestAborted.IsCancellationRequested)
        {
            return;
        }

        logger.LogError(context.Exception, "{Method} {Path} failed", http.Request.Method, http.Request.Path);
        await Results.Problem("Something went wrong. Try again.", statusCode: 500).ExecuteAsync(http);
        context.Result = new EmptyResult();
    }
}
