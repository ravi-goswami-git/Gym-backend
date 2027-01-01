using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Filters;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/admin/reports")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Reports)]
public class ReportsController(AppDbContext db) : ControllerBase
{
    /// <summary>The last 12 months, newest first, split at month ends in the gym's own time.</summary>
    [HttpGet]
    public async Task<IResult> Report(CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        var thisMonth = new DateOnly(clock.Today.Year, clock.Today.Month, 1);
        var months = new List<object>();
        for (var i = 0; i < 12; i++)
        {
            var first = thisMonth.AddMonths(-i);
            var next = first.AddMonths(1);
            var (from, to) = (clock.StartOf(first), clock.StartOf(next));
            // The gym's own row, so that one query brings all the figures.
            var sum = await db.Gyms.Select(g => new
            {
                Income = db.Payments.Where(p => p.PaidAt >= from && p.PaidAt < to).Sum(p => (decimal?)p.Amount) ?? 0,
                Refunds = db.Refunds.Where(r => r.RefundedAt >= from && r.RefundedAt < to).Sum(r => (decimal?)r.Amount) ?? 0,
                Leads = db.Leads.Count(l => l.CreatedOn >= first && l.CreatedOn < next),
                Converted = db.Leads.Count(l => l.CreatedOn >= first && l.CreatedOn < next && l.Status == LeadStatus.Converted),
                Expenses = db.Expenses.Where(e => e.SpentOn >= first && e.SpentOn < next).Sum(e => (decimal?)e.Amount) ?? 0,
                NewMembers = db.Members.Count(m => m.JoinedOn >= first && m.JoinedOn < next),
                CheckIns = db.Attendances.Count(a => a.CheckInAt >= from && a.CheckInAt < to),
            }).SingleAsync(ct);
            months.Add(new
            {
                Id = first.Year * 100 + first.Month, Month = first, sum.Income, sum.Refunds, sum.Expenses, Profit = sum.Income - sum.Refunds - sum.Expenses,
                sum.Leads, sum.Converted, sum.NewMembers, sum.CheckIns,
            });
        }
        return Results.Ok(months);
    }

    [HttpGet("branches")]
    public async Task<IResult> Branches(DateOnly? month, CancellationToken ct)
    {
        var (first, next, from, to) = await Month(month, ct);
        return Results.Ok(await db.Branches.OrderBy(b => b.Name).Select(b => new
        {
            b.Id, b.Name,
            Members = db.Members.Count(m => m.BranchId == b.Id && m.User.IsActive),
            NewMembers = db.Members.Count(m => m.BranchId == b.Id && m.JoinedOn >= first && m.JoinedOn < next),
            CheckIns = db.Attendances.Count(a => a.BranchId == b.Id && a.CheckInAt >= from && a.CheckInAt < to),
            Income = (db.Payments.Where(p => p.Invoice.Member.BranchId == b.Id && p.PaidAt >= from && p.PaidAt < to).Sum(p => (decimal?)p.Amount) ?? 0)
                - (db.Refunds.Where(r => r.Invoice.Member.BranchId == b.Id && r.RefundedAt >= from && r.RefundedAt < to).Sum(r => (decimal?)r.Amount) ?? 0),
            Expenses = db.Expenses.Where(e => e.BranchId == b.Id && e.SpentOn >= first && e.SpentOn < next).Sum(e => (decimal?)e.Amount) ?? 0,
        }).ToListAsync(ct));
    }

    [HttpGet("trainers")]
    public async Task<IResult> Trainers(DateOnly? month, CancellationToken ct)
    {
        var (_, _, from, to) = await Month(month, ct);
        return Results.Ok(await db.Trainers.OrderBy(t => t.FullName).Select(t => new
        {
            t.Id, t.FullName,
            Members = db.Members.Count(m => m.TrainerId == t.Id && m.User.IsActive),
            Sessions = db.ClassSessions.Count(s => s.TrainerId == t.Id && !s.IsCancelled && s.StartsAt >= from && s.StartsAt < to),
            Cancelled = db.ClassSessions.Count(s => s.TrainerId == t.Id && s.IsCancelled && s.StartsAt >= from && s.StartsAt < to),
            Attended = db.ClassBookings.Count(b => b.ClassSession.TrainerId == t.Id && b.Status == BookingStatus.Attended
                && b.ClassSession.StartsAt >= from && b.ClassSession.StartsAt < to),
        }).ToListAsync(ct));
    }

    [HttpGet("methods")]
    public async Task<IResult> Methods(DateOnly? month, CancellationToken ct)
    {
        var (_, _, from, to) = await Month(month, ct);
        var paid = await db.Payments.Where(p => p.PaidAt >= from && p.PaidAt < to)
            .GroupBy(p => p.Method).Select(g => new { g.Key, Sum = g.Sum(p => p.Amount), Count = g.Count() }).ToListAsync(ct);
        var refunded = await db.Refunds.Where(r => r.RefundedAt >= from && r.RefundedAt < to)
            .GroupBy(r => r.Method).Select(g => new { g.Key, Sum = g.Sum(r => r.Amount) }).ToListAsync(ct);
        return Results.Ok(Enum.GetValues<PaymentMethod>().Select(m => new
        {
            Id = (int)m, Method = m, Count = paid.Find(p => p.Key == m)?.Count ?? 0,
            Received = paid.Find(p => p.Key == m)?.Sum ?? 0, Refunded = refunded.Find(r => r.Key == m)?.Sum ?? 0,
        }));
    }

    /// <summary>The first moment and day of the month that holds this day, and of the month after it.</summary>
    private async Task<(DateOnly First, DateOnly Next, DateTime From, DateTime To)> Month(DateOnly? day, CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        // Stays inside the years a time zone can convert.
        var date = day is { Year: >= 2000 and <= 2200 } given ? given : clock.Today;
        var first = new DateOnly(date.Year, date.Month, 1);
        return (first, first.AddMonths(1), clock.StartOf(first), clock.StartOf(first.AddMonths(1)));
    }
}
