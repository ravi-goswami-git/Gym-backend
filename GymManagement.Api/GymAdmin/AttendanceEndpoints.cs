using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.GymAdmin;

public record CheckInRequest(int MemberId, int BranchId);

public static class AttendanceEndpoints
{
    public static void MapAttendance(this IEndpointRouteBuilder app)
    {
        var attendance = app.Area(AccessArea.Attendance);
        attendance.MapGet("/attendance", ListAttendance);
        attendance.MapPost("/attendance", CheckIn);
        attendance.MapPut("/attendance/{id:int}/check-out", CheckOut);
    }

    private static async Task<IResult> ListAttendance(DateOnly? day, AppDbContext db, CancellationToken ct)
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

    private static async Task<IResult> CheckIn(CheckInRequest request, AppDbContext db, CancellationToken ct)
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

    private static async Task<IResult> CheckOut(int id, AppDbContext db, CancellationToken ct)
    {
        var attendance = await db.Attendances.SingleOrDefaultAsync(a => a.Id == id, ct);
        if (attendance == null)
        {
            return Results.NotFound();
        }

        attendance.CheckOutAt ??= DateTime.UtcNow;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(id));
    }
}
