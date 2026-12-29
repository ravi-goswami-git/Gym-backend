using System.Security.Claims;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.GymAdmin;

/// <param name="Before">The same figure one period earlier.</param>
public record Stat(decimal Now, decimal Before);

public record TrendDay(DateOnly Day, int? CheckIns, int? NewMembers);

public record PlanShare(string Name, int Count);

public record Activity(string Kind, string Name, DateTime At, decimal? Amount);

public record TodayCounts(int? CheckIns, int? NewMembers, int? ClassBookings, int? ExpiringSoon);

/// <summary>
/// A null figure means the Admin's role has no access to its area. Members and ActiveMemberships have no earlier
/// figure, because the database does not record when somebody became inactive.
/// </summary>
public record DashboardResponse(int? Members, int? ActiveMemberships, Stat? CheckIns, Stat? Revenue,
    List<TrendDay>? Trend, List<PlanShare>? Plans, List<Activity> Activity, TodayCounts Today);

public static class DashboardEndpoints
{
    public static void MapDashboard(this IEndpointRouteBuilder app) => app.MapGet("/dashboard", Get);

    private static async Task<IResult> Get(
        int? days, int? branchId, ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var period = Math.Clamp(days ?? 30, 7, 90);
        var access = await GymAdminEndpoints.AccessOf(user, db, ct);
        var clock = await GymClock.Load(db, ct);
        var today = clock.Today;
        var firstDay = today.AddDays(1 - period);
        var (from, before, midnight, tomorrow) = (clock.StartOf(firstDay), clock.StartOf(firstDay.AddDays(-period)),
            clock.StartOf(today), clock.StartOf(today.AddDays(1)));

        var members = db.Members.Where(m => branchId == null || m.BranchId == branchId);
        var visits = db.Attendances.Where(a => branchId == null || a.BranchId == branchId);
        var memberships = db.Memberships.Where(m =>
            m.Status == MembershipStatus.Active && (branchId == null || m.Member.BranchId == branchId));
        var payments = db.Payments.Where(p => branchId == null || p.Invoice.Member.BranchId == branchId);

        int? activeMembers = null, activeMemberships = null;
        Stat? visitStat = null, revenueStat = null;
        List<PlanShare>? plans = null;
        List<DateOnly>? joined = null;
        List<DateTime>? checkIns = null;
        int? expiring = null, bookings = null;
        var activity = new List<Activity>();

        if (access.ContainsKey(AccessArea.Members))
        {
            activeMembers = await members.CountAsync(m => m.User.IsActive, ct);
            joined = await members.Where(m => m.JoinedOn >= firstDay && m.JoinedOn <= today).Select(m => m.JoinedOn).ToListAsync(ct);
            var newest = await members.OrderByDescending(m => m.Id).Take(6)
                .Select(m => new { m.User.FullName, m.User.CreatedAt }).ToListAsync(ct);
            activity.AddRange(newest.Select(m => new Activity("Joined", m.FullName, clock.Local(m.CreatedAt), null)));
        }
        if (access.ContainsKey(AccessArea.Attendance))
        {
            checkIns = await visits.Where(a => a.CheckInAt >= from && a.CheckInAt < tomorrow).Select(a => a.CheckInAt).ToListAsync(ct);
            visitStat = new Stat(checkIns.Count, await visits.CountAsync(a => a.CheckInAt >= before && a.CheckInAt < from, ct));
            var latest = await visits.OrderByDescending(a => a.CheckInAt).Take(6)
                .Select(a => new { a.Member.User.FullName, a.CheckInAt }).ToListAsync(ct);
            activity.AddRange(latest.Select(a => new Activity("CheckIn", a.FullName, clock.Local(a.CheckInAt), null)));
        }
        if (access.ContainsKey(AccessArea.Payments))
        {
            var current = memberships.Where(m => m.StartDate <= today && m.EndDate >= today);
            activeMemberships = await current.CountAsync(ct);
            plans = (await current.GroupBy(m => m.MembershipPlan.Name).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct))
                .OrderByDescending(p => p.Count).Select(p => new PlanShare(p.Key, p.Count)).ToList();
            expiring = await db.EndingSoon(today).CountAsync(m => branchId == null || m.Member.BranchId == branchId, ct);
            revenueStat = new Stat(
                await payments.Where(p => p.PaidAt >= from && p.PaidAt < tomorrow).SumAsync(p => (decimal?)p.Amount, ct) ?? 0,
                await payments.Where(p => p.PaidAt >= before && p.PaidAt < from).SumAsync(p => (decimal?)p.Amount, ct) ?? 0);
            var latest = await payments.OrderByDescending(p => p.PaidAt).Take(6)
                .Select(p => new { p.Invoice.Member.User.FullName, p.PaidAt, p.Amount }).ToListAsync(ct);
            activity.AddRange(latest.Select(p => new Activity("Payment", p.FullName, clock.Local(p.PaidAt), p.Amount)));
        }
        if (access.ContainsKey(AccessArea.Classes))
        {
            bookings = await db.ClassBookings.CountAsync(b => b.Status != BookingStatus.Cancelled && !b.ClassSession.IsCancelled
                && b.ClassSession.StartsAt >= midnight && b.ClassSession.StartsAt < tomorrow
                && (branchId == null || b.ClassSession.GymClass.BranchId == branchId), ct);
        }

        List<TrendDay>? trend = null;
        if (checkIns != null || joined != null)
        {
            var visitsByDay = checkIns?.CountBy(at => DateOnly.FromDateTime(clock.Local(at))).ToDictionary();
            var joinedByDay = joined?.CountBy(day => day).ToDictionary();
            trend = Enumerable.Range(0, period).Select(i => firstDay.AddDays(i)).Select(day =>
                new TrendDay(day, visitsByDay?.GetValueOrDefault(day), joinedByDay?.GetValueOrDefault(day))).ToList();
        }

        return Results.Ok(new DashboardResponse(activeMembers, activeMemberships, visitStat, revenueStat, trend, plans,
            activity.OrderByDescending(a => a.At).Take(6).ToList(),
            new TodayCounts(trend?[^1].CheckIns, trend?[^1].NewMembers, bookings, expiring)));
    }
}
