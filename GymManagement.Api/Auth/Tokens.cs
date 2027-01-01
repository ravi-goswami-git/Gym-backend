using System.Security.Claims;
using System.Text;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GymManagement.Api.Auth;

public class Tokens(SymmetricSecurityKey key)
{
    public const string GymClaim = "gym";
    public const string SlugClaim = "slug";
    public const string MustChangePasswordClaim = "mcp";
    private const string VersionClaim = "ver";
    private const string Issuer = "gym-management";
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);

    public static SymmetricSecurityKey ReadKey(IConfiguration configuration)
    {
        var bytes = Encoding.UTF8.GetBytes(configuration["Jwt:Key"] ?? "");
        return bytes.Length >= 32
            ? new SymmetricSecurityKey(bytes)
            : throw new InvalidOperationException("Set Jwt:Key to a random secret of at least 32 characters. See README.md.");
    }

    public (string Token, DateTime ExpiresAt) Create(AppUser user)
    {
        var expiresAt = DateTime.UtcNow.Add(Lifetime);
        var claims = new Dictionary<string, object>
        {
            ["sub"] = user.Id.ToString(),
            ["role"] = user.Role.ToString(),
            [VersionClaim] = user.TokenVersion.ToString(),
        };
        if (user.GymId is { } gymId)
        {
            claims[GymClaim] = gymId.ToString();
            claims[SlugClaim] = user.Gym!.Slug!;
        }

        if (user.MustChangePassword)
        {
            claims[MustChangePasswordClaim] = "true";
        }

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Issuer,
            Claims = claims,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        });
        return (token, expiresAt);
    }

    public static void Configure(JwtBearerOptions options, SymmetricSecurityKey key)
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = Issuer,
            ValidAudience = Issuer,
            IssuerSigningKey = key,
            RoleClaimType = "role",
            NameClaimType = "sub",
        };
        options.Events = new JwtBearerEvents { OnTokenValidated = CheckStillAllowed };
    }

    /// <summary>Checked on every request, so suspension and password changes take effect at once.</summary>
    private static async Task CheckStillAllowed(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        var id = int.Parse(principal.FindFirstValue("sub")!);
        var version = int.Parse(principal.FindFirstValue(VersionClaim)!);
        var slug = principal.FindFirstValue(SlugClaim);
        if (slug != null)
        {
            // The request has no user yet, so this points it at the gym's own database.
            context.HttpContext.RequestServices.GetRequiredService<CurrentGym>().ActAs(int.Parse(principal.FindFirstValue(GymClaim)!), slug);
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

        var allowed = await db.Users.AnyAsync(u =>
            // The main database is only for Super Admins.
            u.Id == id && u.IsActive && u.TokenVersion == version && (slug == null ? u.Role == UserRole.SuperAdmin : u.Gym!.IsActive),
            context.HttpContext.RequestAborted);
        if (!allowed)
        {
            context.Fail("This session is no longer valid.");
        }
    }
}
