using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.Services;

/// <summary>Lists and saves the logins of a gym's Admins and tenant admins.</summary>
public static class GymPeople
{
    public static async Task<IResult> ListPeople(UserRole role, AppDbContext db, CancellationToken ct) =>
        Results.Ok(await db.Users.Where(u => u.Role == role).OrderBy(u => u.FullName).Select(u => new
        {
            u.Id, u.FullName, u.Email, u.Phone, u.AdminRoleId, RoleName = u.AdminRole!.Name, u.IsActive,
        }).ToListAsync(ct));

    /// <summary>Saves an Admin or a tenant admin. The caller decides which, never the request.</summary>
    public static async Task<IResult> SavePerson(
        int? id, AdminRequest request, UserRole role, AppDbContext db, IPasswordHasher<AppUser> hasher, CancellationToken ct)
    {
        var isNew = id == null || id == 0;
        if (isNew && request.Password == null)
        {
            return Invalid(nameof(request.Password), "Enter a temporary password.");
        }
        if (role == UserRole.Admin && request.AdminRoleId == null)
        {
            return Invalid(nameof(request.AdminRoleId), "Choose a role.");
        }

        var person = isNew
            ? db.Users.Add(new AppUser { Email = "", FullName = "", Role = role }).Entity
            : await db.Users.SingleOrDefaultAsync(u => u.Id == id && u.Role == role, ct);
        if (person == null)
        {
            return Results.NotFound();
        }

        person.FullName = request.FullName.Trim();
        person.Email = request.Email.Trim();
        person.Phone = request.Phone;
        person.AdminRoleId = role == UserRole.Admin ? request.AdminRoleId : null;
        person.IsActive = request.IsActive;
        if (request.Password != null)
        {
            person.SetTemporaryPassword(request.Password, hasher);
        }

        return await Save(db, ct) ?? Results.Ok(new SavedResponse(person.Id));
    }

    /// <summary>Signs the person out everywhere. They must choose their own password at the next sign-in.</summary>
    public static void SetTemporaryPassword(this AppUser user, string password, IPasswordHasher<AppUser> hasher)
    {
        user.PasswordHash = hasher.HashPassword(user, password);
        user.MustChangePassword = true;
        user.TokenVersion++;
    }
}
