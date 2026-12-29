using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Auth;

public record LoginRequest(
    [Required, EmailAddress, MaxLength(200)] string Email,
    [Required, MaxLength(128)] string Password);

public record ChangePasswordRequest(
    [Required, MaxLength(128)] string CurrentPassword,
    [Required, MinLength(8), MaxLength(128)] string NewPassword);

public record UserResponse(int Id, string FullName, string Email, UserRole Role, int? GymId, string? GymName,
    bool MustChangePassword, Dictionary<AccessArea, AccessLevel>? Access);

public record LoginResponse(string Token, DateTime ExpiresAt, UserResponse User);

public static class AuthEndpoints
{
    public const string RateLimit = "auth";

    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth");
        auth.MapPost("/login", Login).AllowAnonymous().RequireRateLimiting(RateLimit).AddEndpointFilter(SharedLoginLimit.Check);
        auth.MapGet("/me", Me);
        auth.MapPost("/change-password", ChangePassword).RequireRateLimiting(RateLimit).AddEndpointFilter(SharedLoginLimit.Check);
    }

    private static async Task<IResult> Login(
        LoginRequest request, AppDbContext db, IPasswordHasher<AppUser> hasher, Tokens tokens, CancellationToken ct)
    {
        var email = request.Email.Trim();
        var user = await db.Users.Include(u => u.Gym).Include(u => u.AdminRole!.Access)
            .SingleOrDefaultAsync(u => u.Email == email, ct);

        if (user == null)
        {
            // Same work as a real check, so response time does not reveal which emails exist.
            hasher.HashPassword(null!, request.Password);
            return InvalidLogin();
        }
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            return InvalidLogin();
        }

        if (!user.IsActive || user.Gym is { IsActive: false })
        {
            return Results.Problem("This account is suspended. Contact your administrator.", statusCode: 403);
        }

        return Results.Ok(SignedIn(user, tokens));
    }

    private static async Task<IResult> Me(ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        Results.Ok(ToResponse(await CurrentUser(principal, db, ct)));

    private static async Task<IResult> ChangePassword(
        ChangePasswordRequest request, ClaimsPrincipal principal, AppDbContext db,
        IPasswordHasher<AppUser> hasher, Tokens tokens, CancellationToken ct)
    {
        var user = await CurrentUser(principal, db, ct);
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            return ApiResults.Invalid(nameof(request.CurrentPassword), "The current password is wrong.");
        }

        if (request.NewPassword == request.CurrentPassword)
        {
            return ApiResults.Invalid(nameof(request.NewPassword), "Choose a password that is different from the current one.");
        }

        user.PasswordHash = hasher.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;
        user.TokenVersion++;
        await db.SaveChangesAsync(ct);
        return Results.Ok(SignedIn(user, tokens));
    }

    private static Task<AppUser> CurrentUser(ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var id = int.Parse(principal.FindFirstValue("sub")!);
        return db.Users.Include(u => u.Gym).Include(u => u.AdminRole!.Access).SingleAsync(u => u.Id == id, ct);
    }

    private static IResult InvalidLogin() => Results.Problem("Email or password is wrong.", statusCode: 401);

    private static LoginResponse SignedIn(AppUser user, Tokens tokens)
    {
        var (token, expiresAt) = tokens.Create(user);
        return new LoginResponse(token, expiresAt, ToResponse(user));
    }

    private static UserResponse ToResponse(AppUser user) =>
        new(user.Id, user.FullName, user.Email, user.Role, user.GymId, user.Gym?.Name,
            user.MustChangePassword, user.AdminRole?.Access.ToDictionary(a => a.Area, a => a.Level));
}
