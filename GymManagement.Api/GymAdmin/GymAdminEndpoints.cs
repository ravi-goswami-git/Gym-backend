using System.Security.Claims;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace GymManagement.Api.GymAdmin;

/// <summary>What an Admin does inside their own gym. AppDbContext limits every query and write to that gym.</summary>
public static class GymAdminEndpoints
{
    // shortcut: long lists stop here, add paging when a gym outgrows it.
    public const int MaxRows = 500;

    public static void MapGymAdmin(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api/admin").RequireAuthorization(p => p.RequireRole(nameof(UserRole.Admin)));
        admin.MapGet("/options", Options);
        admin.MapDashboard();
        admin.MapBranches();
        admin.MapTrainers();
        admin.MapMembershipPlans();
        admin.MapMembers();
        admin.MapMemberships();
        admin.MapPayments();
        admin.MapAttendance();
        admin.MapClasses();
        admin.MapTraining();
        admin.MapEquipment();
        admin.MapExpenses();
        admin.MapReports();
        admin.MapNews();
    }

    /// <summary>A group that needs View to read and Manage to change. Read from the database, so role edits apply at once.</summary>
    public static RouteGroupBuilder Area(this IEndpointRouteBuilder app, AccessArea area)
    {
        var group = app.MapGroup("");
        group.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var access = await AccessOf(http.User, http.RequestServices.GetRequiredService<AppDbContext>(), http.RequestAborted);
            var allowed = access.TryGetValue(area, out var level)
                && (level == AccessLevel.Manage || HttpMethods.IsGet(http.Request.Method));
            return allowed ? await next(context) : Results.Problem("Your role does not allow this.", statusCode: 403);
        });
        return group;
    }

    public static int UserId(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue("sub")!);

    public static Task<Dictionary<AccessArea, AccessLevel>> AccessOf(ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var id = user.UserId();
        return db.Users.Where(u => u.Id == id).SelectMany(u => u.AdminRole!.Access)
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

    /// <summary>Names for the choices in forms, limited to what the Admin's role needs.</summary>
    private static async Task<IResult> Options(ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var access = await AccessOf(user, db, ct);
        bool Any(params AccessArea[] areas) => areas.Any(access.ContainsKey);

        var branches = await db.Branches.Where(b => b.IsActive).OrderBy(b => b.Name)
            .Select(b => new { b.Id, b.Name }).ToListAsync(ct);
        var trainers = Any(AccessArea.Trainers, AccessArea.Members, AccessArea.Classes, AccessArea.Training)
            ? await db.Trainers.Where(t => t.IsActive).OrderBy(t => t.FullName)
                .Select(t => new { t.Id, Name = t.FullName }).ToListAsync(ct)
            : [];
        var members = Any(AccessArea.Members, AccessArea.Payments, AccessArea.Attendance, AccessArea.Classes, AccessArea.Training)
            ? await db.Members.Where(m => m.User.IsActive).OrderBy(m => m.User.FullName)
                .Select(m => new { m.Id, Name = m.User.FullName + " (" + m.MemberCode + ")", m.BranchId }).ToListAsync(ct)
            : [];
        var plans = Any(AccessArea.MembershipPlans, AccessArea.Payments)
            ? await db.MembershipPlans.Where(p => p.IsActive).OrderBy(p => p.Name)
                .Select(p => new { p.Id, p.Name, p.Price, p.DurationMonths }).ToListAsync(ct)
            : [];
        var today = (await GymClock.Load(db, ct)).Today;
        return Results.Ok(new { today, branches, trainers, members, plans });
    }
}
