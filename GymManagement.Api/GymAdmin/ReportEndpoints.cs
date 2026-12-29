using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.GymAdmin;

public static class ReportEndpoints
{
    public static void MapReports(this IEndpointRouteBuilder app)
    {
        app.Area(AccessArea.Reports).MapGet("/reports", Report);
    }

    /// <summary>The last 12 months, newest first, split at month ends in the gym's own time.</summary>
    private static async Task<IResult> Report(AppDbContext db, CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        var thisMonth = new DateOnly(clock.Today.Year, clock.Today.Month, 1);
        var months = new List<object>();
        for (var i = 0; i < 12; i++)
        {
            var first = thisMonth.AddMonths(-i);
            var next = first.AddMonths(1);
            var (from, to) = (clock.StartOf(first), clock.StartOf(next));
            // The gym's own row, so that one query brings all four figures.
            var sum = await db.Gyms.Select(g => new
            {
                Income = db.Payments.Where(p => p.PaidAt >= from && p.PaidAt < to).Sum(p => (decimal?)p.Amount) ?? 0,
                Expenses = db.Expenses.Where(e => e.SpentOn >= first && e.SpentOn < next).Sum(e => (decimal?)e.Amount) ?? 0,
                NewMembers = db.Members.Count(m => m.JoinedOn >= first && m.JoinedOn < next),
                CheckIns = db.Attendances.Count(a => a.CheckInAt >= from && a.CheckInAt < to),
            }).SingleAsync(ct);
            months.Add(new
            {
                Id = first.Year * 100 + first.Month, Month = first, sum.Income, sum.Expenses, Profit = sum.Income - sum.Expenses,
                sum.NewMembers, sum.CheckIns,
            });
        }
        return Results.Ok(months);
    }
}
