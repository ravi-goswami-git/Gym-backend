using StackExchange.Redis;

namespace GymManagement.Api.Auth;

/// <summary>Counts sign-in attempts in Redis, so the limit holds across every copy of the API behind the load balancer.</summary>
public static class SharedLoginLimit
{
    public const int PerMinute = 10;

    public static async ValueTask<object?> Check(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var redis = http.RequestServices.GetService<IConnectionMultiplexer>();
        if (redis == null)
        {
            return await next(context);
        }

        try
        {
            var key = $"gym:sign-in:{http.Connection.RemoteIpAddress}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60}";
            var db = redis.GetDatabase();
            var attempts = await db.StringIncrementAsync(key);
            await db.KeyExpireAsync(key, TimeSpan.FromMinutes(2));
            if (attempts > PerMinute)
            {
                return Results.StatusCode(StatusCodes.Status429TooManyRequests);
            }
        }
        catch (Exception e) when (e is RedisException or TimeoutException)
        {
            // Sign-in keeps working without Redis: each copy of the API still applies its own limit.
            http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(SharedLoginLimit))
                .LogWarning(e, "Redis is not available, so sign-in attempts are counted per API copy");
        }

        return await next(context);
    }
}
