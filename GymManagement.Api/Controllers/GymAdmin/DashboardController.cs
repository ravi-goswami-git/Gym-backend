using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/admin/dashboard")]
[Authorize(Roles = GymAccess.AdminRoles)]
public class DashboardController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> GetDashboard(int? days, int? branchId, CancellationToken ct)
    {
        var period = Math.Clamp(days ?? 30, 7, 90);
        var access = await GymAccess.AccessOf(User, db, ct);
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
        var refunds = db.Refunds.Where(r => branchId == null || r.Invoice.Member.BranchId == branchId);

        int? activeMembers = null, activeMemberships = null;
        Stat? visitStat = null, revenueStat = null, expenseStat = null;
        int? unpaid = null, followUps = null, lowStock = null, servicesDue = null, leaveRequests = null;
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
            revenueStat = new Stat(        (await payments.Where(p => p.PaidAt >= from && p.PaidAt < tomorrow).SumAsync(p => (decimal?)p.Amount, ct) ?? 0)
                    - (await refunds.Where(r => r.RefundedAt >= from && r.RefundedAt < tomorrow).SumAsync(r => (decimal?)r.Amount, ct) ?? 0),
                (await payments.Where(p => p.PaidAt >= before && p.PaidAt < from).SumAsync(p => (decimal?)p.Amount, ct) ?? 0)
                    - (await refunds.Where(r => r.RefundedAt >= before && r.RefundedAt < from).SumAsync(r => (decimal?)r.Amount, ct) ?? 0));
            unpaid = await db.Invoices.CountAsync(i => !i.IsCancelled && (branchId == null || i.Member.BranchId == branchId)
                && i.Total > (db.Payments.Where(p => p.InvoiceId == i.Id).Sum(p => (decimal?)p.Amount) ?? 0), ct);
            var latest = await payments.OrderByDescending(p => p.PaidAt).Take(6)
                .Select(p => new { p.Invoice.Member.User.FullName, p.PaidAt, p.Amount }).ToListAsync(ct);
            activity.AddRange(latest.Select(p => new Activity("Payment", p.FullName, clock.Local(p.PaidAt), p.Amount)));
        }
        if (access.ContainsKey(AccessArea.Classes))
        {
            bookings = await db.ClassBookings.CountAsync(b => b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Waitlisted && !b.ClassSession.IsCancelled
                && b.ClassSession.StartsAt >= midnight && b.ClassSession.StartsAt < tomorrow
                && (branchId == null || b.ClassSession.GymClass.BranchId == branchId), ct);
        }

        if (access.ContainsKey(AccessArea.Expenses))
        {
            // The expenses of the whole gym have no branch, so a branch shows only its own.
            var expenses = db.Expenses.Where(e => branchId == null || e.BranchId == branchId);
            expenseStat = new Stat(        await expenses.Where(e => e.SpentOn >= firstDay && e.SpentOn <= today).SumAsync(e => (decimal?)e.Amount, ct) ?? 0,
                await expenses.Where(e => e.SpentOn >= firstDay.AddDays(-period) && e.SpentOn < firstDay).SumAsync(e => (decimal?)e.Amount, ct) ?? 0);
        }
        if (access.ContainsKey(AccessArea.Leads))
        {
            followUps = await db.Leads.CountAsync(l => l.FollowUpOn <= today && (branchId == null || l.BranchId == branchId), ct);
        }
        if (access.ContainsKey(AccessArea.Inventory))
        {
            lowStock = await db.Products.CountAsync(p => p.IsActive && p.Movements.Sum(m => m.Quantity) <= p.LowStockAt, ct);
        }
        if (access.ContainsKey(AccessArea.Equipment))
        {
            // The same rule as the Equipment screen: only the newest service counts.
            servicesDue = await db.Equipment.CountAsync(e => e.Status != EquipmentStatus.Retired && (branchId == null || e.BranchId == branchId)
                && e.History.Where(h => h.Kind == EquipmentEventKind.Service).OrderByDescending(h => h.HappenedOn).ThenByDescending(h => h.Id)
                    .Select(h => h.NextServiceOn).FirstOrDefault() < today, ct);
        }
        if (access.ContainsKey(AccessArea.Staff))
        {
            leaveRequests = await db.Leaves.CountAsync(l => l.Status == LeaveStatus.Pending
                && (branchId == null || l.Employee!.BranchId == branchId || l.Trainer!.BranchId == branchId), ct);
        }

        List<TrendDay>? trend = null;
        if (checkIns != null || joined != null)
        {
            var visitsByDay = checkIns?.CountBy(at => DateOnly.FromDateTime(clock.Local(at))).ToDictionary();
            var joinedByDay = joined?.CountBy(day => day).ToDictionary();
            trend = Enumerable.Range(0, period).Select(i => firstDay.AddDays(i)).Select(day =>
                new TrendDay(day, visitsByDay?.GetValueOrDefault(day), joinedByDay?.GetValueOrDefault(day))).ToList();
        }

        return Results.Ok(new DashboardResponse(activeMembers, activeMemberships, visitStat, revenueStat, expenseStat, trend, plans,
            activity.OrderByDescending(a => a.At).Take(6).ToList(),
            new TodayCounts(trend?[^1].CheckIns, trend?[^1].NewMembers, bookings, expiring),
            new ToDo(unpaid, followUps, lowStock, servicesDue, leaveRequests)));
    }
}
