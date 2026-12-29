using System.Security.Claims;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.GymAdmin;

/// <param name="DaysLeft">0 on the last day, negative once it has ended.</param>
public record ExpiryResponse(int Id, string MemberName, string MemberCode, string? Phone, string PlanName, DateOnly EndsOn, int DaysLeft,
    MembershipStatus Status);

/// <summary>Tells Admins and members about memberships that end soon. Worked out on each request, so nothing can be missed or go stale.</summary>
public static class ExpiryEndpoints
{
    private const int NoticeDays = 7;

    public static void MapExpiry(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/admin/expiring", ForAdmin).RequireAuthorization(p => p.RequireRole(nameof(UserRole.Admin)));
        app.MapGet("/api/member/membership", ForMember).RequireAuthorization(p => p.RequireRole(nameof(UserRole.User)));
    }

    /// <summary>Memberships ending within the notice period. A member who has already renewed is left out.</summary>
    public static IQueryable<Membership> EndingSoon(this AppDbContext db, DateOnly today)
    {
        var last = today.AddDays(NoticeDays);
        return db.Latest().Where(m => m.EndDate >= today && m.EndDate <= last && m.Member.User.IsActive);
    }

    /// <summary>Each member's membership that ends last.</summary>
    private static IQueryable<Membership> Latest(this AppDbContext db) =>
        db.Memberships.Where(m => m.Status != MembershipStatus.Cancelled && !db.Memberships.Any(later =>
            later.MemberId == m.MemberId && later.Status != MembershipStatus.Cancelled && later.EndDate > m.EndDate));

    private static async Task<IResult> ForAdmin(ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var access = await GymAdminEndpoints.AccessOf(user, db, ct);
        if (!access.ContainsKey(AccessArea.Members) && !access.ContainsKey(AccessArea.Payments))
        {
            return Results.Ok(Array.Empty<ExpiryResponse>());
        }

        var today = (await GymClock.Load(db, ct)).Today;
        return Results.Ok(await Read(db.EndingSoon(today), today, ct));
    }

    /// <summary>The signed-in member's own membership, as a list that is empty when there is none.</summary>
    private static async Task<IResult> ForMember(ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var id = user.UserId();
        var today = (await GymClock.Load(db, ct)).Today;
        return Results.Ok(await Read(db.Latest().Where(m => m.Member.UserId == id), today, ct));
    }

    private static async Task<List<ExpiryResponse>> Read(IQueryable<Membership> memberships, DateOnly today, CancellationToken ct)
    {
        var rows = await memberships.OrderBy(m => m.EndDate).ThenBy(m => m.Member.User.FullName).Select(m => new
        {
            m.Id, m.Member.User.FullName, m.Member.MemberCode, m.Member.User.Phone, PlanName = m.MembershipPlan.Name, m.EndDate, m.Status,
        }).ToListAsync(ct);
        return rows.Select(m => new ExpiryResponse(m.Id, m.FullName, m.MemberCode, m.Phone, m.PlanName, m.EndDate,
            m.EndDate.DayNumber - today.DayNumber, m.Status)).ToList();
    }
}
