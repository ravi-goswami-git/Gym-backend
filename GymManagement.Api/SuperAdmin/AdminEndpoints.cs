using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.SuperAdmin;

/// <param name="Password">A temporary password. Required for a new Admin; on an update, null keeps the current one.</param>
public record AdminRequest(
    [Required, MaxLength(200)] string FullName,
    [Required, EmailAddress, MaxLength(200)] string Email,
    [MaxLength(200)] string? Phone,
    int GymId,
    int AdminRoleId,
    bool IsActive,
    [MinLength(8), MaxLength(128)] string? Password);

public static class AdminEndpoints
{
    public static void MapAdmins(this IEndpointRouteBuilder app)
    {
        app.MapGet("/admins", (AppDbContext db, CancellationToken ct) =>
            db.Users.Where(u => u.Role == UserRole.Admin).OrderBy(u => u.Gym!.Name).ThenBy(u => u.FullName).Select(u => new
            {
                u.Id, u.FullName, u.Email, u.Phone, u.GymId, GymName = u.Gym!.Name,
                u.AdminRoleId, RoleName = u.AdminRole!.Name, u.IsActive,
            }).ToListAsync(ct));
        app.MapPost("/admins", CreateAdmin);
        app.MapPut("/admins/{id:int}", UpdateAdmin);
    }

    private static async Task<IResult> CreateAdmin(
        AdminRequest request, AppDbContext db, IPasswordHasher<AppUser> hasher, CancellationToken ct)
    {
        if (request.Password == null)
        {
            return Invalid(nameof(request.Password), "Enter a temporary password.");
        }

        var admin = db.Users.Add(new AppUser
        {
            Email = "", FullName = "", Role = UserRole.Admin, GymId = request.GymId,
        }).Entity;
        Apply(request, admin, hasher);
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(admin.Id));
    }

    private static async Task<IResult> UpdateAdmin(
        int id, AdminRequest request, AppDbContext db, IPasswordHasher<AppUser> hasher, CancellationToken ct)
    {
        var admin = await db.Users.SingleOrDefaultAsync(u => u.Id == id && u.Role == UserRole.Admin, ct);
        if (admin == null)
        {
            return Results.NotFound();
        }
        // Tokens carry the gym, so a moved Admin would keep the old gym's access until sign-out.
        if (admin.GymId != request.GymId)
        {
            return Invalid(nameof(request.GymId), "An Admin cannot move to another gym. Create a new Admin there.");
        }

        Apply(request, admin, hasher);
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(admin.Id));
    }

    private static void Apply(AdminRequest request, AppUser admin, IPasswordHasher<AppUser> hasher)
    {
        admin.FullName = request.FullName.Trim();
        admin.Email = request.Email.Trim();
        admin.Phone = request.Phone;
        admin.AdminRoleId = request.AdminRoleId;
        admin.IsActive = request.IsActive;
        if (request.Password == null)
        {
            return;
        }

        admin.PasswordHash = hasher.HashPassword(admin, request.Password);
        admin.MustChangePassword = true;
        admin.TokenVersion++;
    }
}
