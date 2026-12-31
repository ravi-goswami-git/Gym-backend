using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using GymManagement.Api.Auth;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Filters;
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
var enumNames = new JsonStringEnumConverter(allowIntegerValues: false);
services.AddControllers(o => o.Filters.Add<ErrorFilter>()).AddJsonOptions(o =>
{
    // For what the API receives.
    o.JsonSerializerOptions.Converters.Add(enumNames);
    o.AllowInputFormatterExceptionMessages = false;
});
// For what the API returns.
services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(enumNames));

services.AddHttpContextAccessor();
services.AddScoped<CurrentGym>();
services.AddScoped<ICurrentGym>(s => s.GetRequiredService<CurrentGym>());
var tenants = new Tenants(connectionString);
services.AddSingleton(tenants);
// The signed-in user's gym decides which database a request uses.
services.AddDbContext<AppDbContext>((s, o) => o.UseMySQL(tenants.ConnectionFor(s.GetRequiredService<CurrentGym>().Slug)));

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
    o.AddPolicy(SharedLoginLimitAttribute.Policy, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = SharedLoginLimitAttribute.PerMinute, Window = TimeSpan.FromMinutes(1) }));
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
app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    // In production, start once with --migrate after each update.
    if (app.Environment.IsDevelopment() || args.Contains("--migrate"))
    {
        await tenants.PrepareAll();
    }

    await FirstSuperAdmin.EnsureAsync(scope.ServiceProvider, app.Configuration);
}

app.Run();
