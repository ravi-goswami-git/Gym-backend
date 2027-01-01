using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Controllers;

/// <summary>A signed-in trainer checks in and out.</summary>
[ApiController]
[Route("api/trainer/attendance")]
[Authorize(Roles = nameof(UserRole.Trainer))]
public class MyAttendanceController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListMyAttendance(CancellationToken ct)
    {
        var trainerId = await TrainerLogin.TrainerId(User, db, ct);
        var clock = await GymClock.Load(db, ct);
        var rows = await db.TrainerAttendances.Where(a => a.TrainerId == trainerId).OrderByDescending(a => a.Id).Take(100)
            .Select(a => new { a.Id, a.CheckInAt, a.CheckOutAt }).ToListAsync(ct);
        return Results.Ok(rows.Select(a => new
        {
            a.Id, CheckInAt = clock.Local(a.CheckInAt), CheckOutAt = a.CheckOutAt == null ? (DateTime?)null : clock.Local(a.CheckOutAt.Value),
            IsOpen = a.CheckOutAt == null && a.CheckInAt >= clock.StartOf(clock.Today),
        }));
    }

    // shortcut: works from any place, limit it to the gym's network when trainers check in from home.
    [HttpPost("check-in")]
    public async Task<IResult> CheckIn(CancellationToken ct)
    {
        await using var transaction = await db.LockGym(ct);
        var trainerId = await TrainerLogin.TrainerId(User, db, ct);
        if (await OpenToday(trainerId, ct) != null)
        {
            return Results.Problem("You are already checked in.", statusCode: 409);
        }

        var attendance = db.TrainerAttendances.Add(new TrainerAttendance { TrainerId = trainerId, CheckInAt = DateTime.UtcNow }).Entity;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(attendance.Id));
    }

    [HttpPost("check-out")]
    public async Task<IResult> CheckOut(CancellationToken ct)
    {
        if (await OpenToday(await TrainerLogin.TrainerId(User, db, ct), ct) is not { } attendance)
        {
            return Results.Problem("You are not checked in.", statusCode: 409);
        }

        attendance.CheckOutAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Results.Ok(new SavedResponse(attendance.Id));
    }

    /// <summary>A forgotten check-out from an earlier day does not block today.</summary>
    private async Task<TrainerAttendance?> OpenToday(int trainerId, CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        var from = clock.StartOf(clock.Today);
        return await db.TrainerAttendances
            .FirstOrDefaultAsync(a => a.TrainerId == trainerId && a.CheckInAt >= from && a.CheckOutAt == null, ct);
    }
}
