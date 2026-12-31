using System.Security.Claims;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace GymManagement.Api.Services;

/// <summary>Who may do what inside a gym. AppDbContext limits every query and write to that gym.</summary>
public static class GymAccess
{
    public const string AdminRoles = nameof(UserRole.TenantAdmin) + "," + nameof(UserRole.Admin);

    // shortcut: long lists stop here, add paging when a gym outgrows it.
    public const int MaxRows = 500;

    /// <summary>What a tenant admin may do.</summary>
    public static readonly Dictionary<AccessArea, AccessLevel> EveryArea =
        Enum.GetValues<AccessArea>().ToDictionary(area => area, _ => AccessLevel.Manage);

    public static int UserId(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue("sub")!);

    public static async Task<Dictionary<AccessArea, AccessLevel>> AccessOf(ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        if (user.IsInRole(nameof(UserRole.TenantAdmin)))
        {
            return EveryArea;
        }

        var id = user.UserId();
        return await db.Users.Where(u => u.Id == id).SelectMany(u => u.AdminRole!.Access)
            .ToDictionaryAsync(a => a.Area, a => a.Level, ct);
    }

    /// <summary>
    /// Starts a transaction that holds the gym's row, so limits, balances and running numbers
    /// cannot be broken by two requests at the same moment.
    /// </summary>
    public static async Task<IDbContextTransaction> LockGym(this AppDbContext db, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Gyms.ExecuteUpdateAsync(s => s.SetProperty(g => g.IsActive, g => g.IsActive), ct);
        return transaction;
    }
}
