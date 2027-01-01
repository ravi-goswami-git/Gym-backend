using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using StackExchange.Redis;

namespace GymManagement.Api.Filters;

/// <summary>Counts sign-in attempts in Redis, so the limit holds across every copy of the API behind the load balancer.</summary>
[AttributeUsage(AttributeTargets.Method)]
public class SharedLoginLimitAttribute : Attribute, IAsyncActionFilter
{
    /// <summary>The name of the limit that each copy of the API applies on its own.</summary>
    public const string Policy = "auth";
    public const int PerMinute = 10;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var redis = http.RequestServices.GetService<IConnectionMultiplexer>();
        if (redis == null)
        {
            await next();
            return;
        }

        try
        {
            var key = $"gym:sign-in:{http.Connection.RemoteIpAddress}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60}";
            var db = redis.GetDatabase();
            var attempts = await db.StringIncrementAsync(key);
            await db.KeyExpireAsync(key, TimeSpan.FromMinutes(2));
            if (attempts > PerMinute)
            {
                context.Result = new StatusCodeResult(StatusCodes.Status429TooManyRequests);
                return;
            }
        }
        catch (Exception e) when (e is RedisException or TimeoutException)
        {
            // Sign-in keeps working without Redis: each copy of the API still applies its own limit.
            http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(SharedLoginLimitAttribute))
                .LogWarning(e, "Redis is not available, so sign-in attempts are counted per API copy");
        }

        await next();
    }
}
