using System.Security.Claims;
using GymManagement.Api.Auth;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Filters;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, Tenants tenants, IPasswordHasher<AppUser> hasher, Tokens tokens) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(SharedLoginLimitAttribute.Policy)]
    [SharedLoginLimit]
    public async Task<IResult> Login(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim();
        var slug = request.Gym?.Trim().ToLowerInvariant();
        var gym = string.IsNullOrEmpty(slug) ? null : await db.Gyms.SingleOrDefaultAsync(g => g.Slug == slug, ct);
        if (gym is { IsPending: true })
        {
            return Results.Problem("Your gym is waiting for approval. You can sign in once it is approved.", statusCode: 403);
        }

        await using var gymDb = tenants.Open(gym?.Slug, gym?.Id);
        var user = await gymDb.Users.Include(u => u.Gym).Include(u => u.AdminRole!.Access)
            .SingleOrDefaultAsync(u => u.Email == email && (gym != null || u.Role == UserRole.SuperAdmin), ct);
        if (gym == null && !string.IsNullOrEmpty(slug))
        {
            user = null;
        }

        if (user == null)
        {
            // Same work as a real check, so response time does not reveal which emails exist.
            hasher.HashPassword(null!, request.Password);
            await LogSignIn(gymDb, gym?.Id, null, "Failed: unknown email", ct);
            return InvalidLogin();
        }
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            await LogSignIn(gymDb, gym?.Id, user, "Failed: wrong password", ct);
            return InvalidLogin();
        }

        if (!user.IsActive || user.Gym is { IsActive: false })
        {
            return Results.Problem("This account is suspended. Contact your administrator.", statusCode: 403);
        }

        await LogSignIn(gymDb, gym?.Id, user, null, ct);
        return Results.Ok(SignedIn(user));
    }

    [HttpGet("me")]
    public async Task<IResult> Me(CancellationToken ct) =>
        Results.Ok(ToResponse(await CurrentUser(ct)));

    [HttpPost("change-password")]
    [EnableRateLimiting(SharedLoginLimitAttribute.Policy)]
    [SharedLoginLimit]
    public async Task<IResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        var user = await CurrentUser(ct);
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
        return Results.Ok(SignedIn(user));
    }

    /// <summary>Also runs for an unknown email, so that response time stays the same.</summary>
    private static Task LogSignIn(AppDbContext db, int? gymId, AppUser? user, string? details, CancellationToken ct)
    {
        db.AuditLogs.Add(new AuditLog
        {
            GymId = gymId, UserId = user?.Id, RecordId = user?.Id, Action = "SignIn", Record = nameof(AppUser), Details = details,
        });
        return db.SaveChangesAsync(ct);
    }

    private Task<AppUser> CurrentUser(CancellationToken ct)
    {
        var id = int.Parse(User.FindFirstValue("sub")!);
        return db.Users.Include(u => u.Gym).Include(u => u.AdminRole!.Access).SingleAsync(u => u.Id == id, ct);
    }

    private static IResult InvalidLogin() => Results.Problem("Gym code, email or password is wrong.", statusCode: 401);

    private LoginResponse SignedIn(AppUser user)
    {
        var (token, expiresAt) = tokens.Create(user);
        return new LoginResponse(token, expiresAt, ToResponse(user));
    }

    private static UserResponse ToResponse(AppUser user) =>
        new(user.Id, user.FullName, user.Email, user.Role, user.GymId, user.Gym?.Name, user.Gym?.Slug,
            user.MustChangePassword,
            user.Role == UserRole.TenantAdmin ? GymAccess.EveryArea : user.AdminRole?.Access.ToDictionary(a => a.Area, a => a.Level));
}
