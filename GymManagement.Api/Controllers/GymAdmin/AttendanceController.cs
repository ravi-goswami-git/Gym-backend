using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Filters;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/admin/attendance")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Attendance)]
public class AttendanceController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListAttendance(DateOnly? day, CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        var date = day ?? clock.Today;
        if (date.Year is < 2000 or > 2200)
        {
            return Invalid(nameof(day), "Enter a valid day.");
        }

        var (from, to) = (clock.StartOf(date), clock.StartOf(date.AddDays(1)));
        var rows = await db.Attendances.Where(a => a.CheckInAt >= from && a.CheckInAt < to)
            .OrderByDescending(a => a.CheckInAt)
            .Select(a => new
            {
                a.Id, MemberName = a.Member.User.FullName, a.Member.MemberCode, BranchName = a.Branch.Name, a.CheckInAt, a.CheckOutAt,
                HasMembership = db.Memberships.Any(s => s.MemberId == a.MemberId
                    && s.Status == MembershipStatus.Active && s.StartDate <= date && s.EndDate >= date),
            }).ToListAsync(ct);
        return Results.Ok(rows.Select(a => new
        {
            a.Id, a.MemberName, a.MemberCode, a.BranchName, a.HasMembership,
            CheckInAt = clock.Local(a.CheckInAt), CheckOutAt = a.CheckOutAt is { } at ? clock.Local(at) : (DateTime?)null,
        }));
    }

    [HttpGet("refused")]
    public async Task<IResult> ListRefused(CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        var rows = await db.RefusedEntries.OrderByDescending(r => r.Id).Take(GymAccess.MaxRows).Select(r => new
        {
            r.Id, MemberName = r.Member.User.FullName, r.Member.MemberCode, BranchName = r.Branch.Name, r.At, r.Reason,
        }).ToListAsync(ct);
        return Results.Ok(rows.Select(r => new { r.Id, r.MemberName, r.MemberCode, r.BranchName, At = clock.Local(r.At), r.Reason }));
    }

    [HttpPost]
    public async Task<IResult> CheckIn(CheckInRequest request, CancellationToken ct)
    {
        await using var transaction = await db.LockGym(ct);
        if (!await db.Members.AnyAsync(m => m.Id == request.MemberId && m.User.IsActive, ct))
        {
            return Invalid(nameof(request.MemberId), "Choose an active member.");
        }

        var clock = await GymClock.Load(db, ct);
        var from = clock.StartOf(clock.Today);
        if (await db.Attendances.AnyAsync(a => a.MemberId == request.MemberId && a.CheckInAt >= from && a.CheckOutAt == null, ct))
        {
            return Results.Problem("This member is already checked in.", statusCode: 409);
        }

        if (await WhyRefused(request.MemberId, clock.Today, ct) is { } reason)
        {
            db.RefusedEntries.Add(new RefusedEntry
            {
                MemberId = request.MemberId, BranchId = request.BranchId, At = DateTime.UtcNow, Reason = reason,
            });
            if (await Save(db, ct) is { } notSaved)
            {
                return notSaved;
            }

            await transaction.CommitAsync(ct);
            return Results.Problem($"Entry refused. {reason}", statusCode: 409);
        }

        var attendance = db.Attendances.Add(new Attendance
        {
            MemberId = request.MemberId, BranchId = request.BranchId, CheckInAt = DateTime.UtcNow,
        }).Entity;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(attendance.Id));
    }

    [HttpPut("{id:int}/check-out")]
    public async Task<IResult> CheckOut(int id, CancellationToken ct)
    {
        var attendance = await db.Attendances.SingleOrDefaultAsync(a => a.Id == id, ct);
        if (attendance == null)
        {
            return Results.NotFound();
        }

        attendance.CheckOutAt ??= DateTime.UtcNow;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(id));
    }

    /// <summary>Why this member may not train today, or null when they may.</summary>
    private async Task<string?> WhyRefused(int memberId, DateOnly today, CancellationToken ct)
    {
        var memberships = await db.Memberships.Where(m => m.MemberId == memberId && m.Status != MembershipStatus.Cancelled)
            .OrderBy(m => m.EndDate).Select(m => new { m.StartDate, m.EndDate, m.Status }).ToListAsync(ct);
        if (memberships.Find(m => m.StartDate <= today && m.EndDate >= today) is { } current)
        {
            return current.Status == MembershipStatus.Frozen ? "The membership is frozen." : null;
        }

        return memberships.LastOrDefault() switch
        {
            null => "No membership.",
            { } last when last.EndDate < today => $"The membership ended on {last.EndDate:yyyy-MM-dd}.",
            _ => "The membership has not started yet.",
        };
    }
}
