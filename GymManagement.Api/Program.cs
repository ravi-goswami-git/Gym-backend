using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using GymManagement.Api.Auth;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.GymAdmin;
using GymManagement.Api.SuperAdmin;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

DotEnv.Load(".env");

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;

var connectionString = builder.Configuration["ConnectionStrings"]
    ?? throw new InvalidOperationException("Set ConnectionStrings. See README.md.");
var jwtKey = Tokens.ReadKey(builder.Configuration);

services.AddOpenApi();
services.AddProblemDetails();
services.AddValidation();
services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

services.AddHttpContextAccessor();
services.AddScoped<CurrentGym>();
services.AddScoped<ICurrentGym>(s => s.GetRequiredService<CurrentGym>());
services.AddDbContext<AppDbContext>(o => o.UseMySQL(connectionString));

services.AddSingleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
services.AddSingleton(new Tokens(jwtKey));
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => Tokens.Configure(o, jwtKey));
// Every endpoint needs a signed-in user unless it says AllowAnonymous.
services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Optional: without it, each copy of the API counts sign-in attempts on its own.
var redis = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrEmpty(redis))
{
    var redisOptions = ConfigurationOptions.Parse(redis);
    redisOptions.AbortOnConnectFail = false;
    redisOptions.BacklogPolicy = BacklogPolicy.FailFast;
    services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect(redisOptions));
}

services.AddHealthChecks();
services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(AuthEndpoints.RateLimit, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = SharedLoginLimit.PerMinute, Window = TimeSpan.FromMinutes(1) }));
});

services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(builder.Configuration["Cors:Origin"] ?? "http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
// Gives the real client address behind the load balancer.
// shortcut: trusts only a load balancer on this machine, add KnownProxies when it runs on another one.
app.UseForwardedHeaders(new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor });
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
// A password chosen by somebody else only opens the account pages, until it is replaced.
app.Use((http, next) =>
    http.User.HasClaim(c => c.Type == Tokens.MustChangePasswordClaim) && !http.Request.Path.StartsWithSegments("/api/auth")
        ? Results.Problem("Change your temporary password first.", statusCode: 403).ExecuteAsync(http)
        : next(http));

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
var api = app.MapGroup("").AddEndpointFilter(ErrorHandler.Handle);
api.MapAuth();
api.MapSuperAdmin();
api.MapGymAdmin();
api.MapExpiry();
api.MapMemberNews();

await using (var scope = app.Services.CreateAsyncScope())
{
    if (app.Environment.IsDevelopment())
    {
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    await FirstSuperAdmin.EnsureAsync(scope.ServiceProvider, app.Configuration);
}

app.Run();
