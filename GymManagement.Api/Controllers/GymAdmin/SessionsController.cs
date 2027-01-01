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
[Route("api/admin/sessions")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Classes)]
public class SessionsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListSessions(CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        var rows = await db.ClassSessions.OrderByDescending(s => s.StartsAt).Take(GymAccess.MaxRows).Select(s => new
        {
            s.Id, s.GymClassId, ClassName = s.GymClass.Name, s.TrainerId, TrainerName = s.Trainer.FullName,
            s.StartsAt, s.EndsAt, s.Capacity, s.IsCancelled,
            Booked = db.ClassBookings.Count(b => b.ClassSessionId == s.Id && b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Waitlisted),
        }).ToListAsync(ct);
        return Results.Ok(rows.Select(s => new
        {
            s.Id, s.GymClassId, s.ClassName, s.TrainerId, s.TrainerName, StartsAt = clock.Local(s.StartsAt),
            Minutes = (int)(s.EndsAt - s.StartsAt).TotalMinutes, s.Capacity, s.IsCancelled, s.Booked,
        }));
    }

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveSession(int? id, SessionRequest request, CancellationToken ct)
    {
        if (request.StartsAt.Year is < 2000 or > 2200)
        {
            return Invalid(nameof(request.StartsAt), "Enter a valid start time.");
        }

        await using var transaction = await db.LockGym(ct);
        var isNew = id == null || id == 0;
        var clock = await GymClock.Load(db, ct);
        var sessions = new List<ClassSession>();
        for (var week = 0; week < (isNew ? request.Weeks ?? 1 : 1); week++)
        {
            var session = isNew ? new ClassSession() : await db.ClassSessions.SingleOrDefaultAsync(s => s.Id == id, ct);
            if (session == null)
            {
                return Results.NotFound();
            }

            session.GymClassId = request.GymClassId;
            session.TrainerId = request.TrainerId;
            session.StartsAt = clock.Utc(request.StartsAt.AddDays(7 * week));
            session.EndsAt = session.StartsAt.AddMinutes(request.Minutes);
            session.Capacity = request.Capacity;
            session.IsCancelled = request.IsCancelled;
            if (!session.IsCancelled && await db.ClassSessions.AnyAsync(s => s.Id != session.Id && s.TrainerId == session.TrainerId
                && !s.IsCancelled && s.StartsAt < session.EndsAt && s.EndsAt > session.StartsAt, ct))
            {
                return Invalid(nameof(request.StartsAt),
                    $"This trainer already has a session at that time on {clock.Local(session.StartsAt):yyyy-MM-dd}.");
            }

            sessions.Add(session);
        }

        if (isNew)
        {
            db.AddRange(sessions);
        }
        else if (await ClassPlaces.Booked(db, id!.Value, ct) is var booked && booked > request.Capacity)
        {
            return Invalid(nameof(request.Capacity), $"{booked} members are already booked.");
        }

        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        if (!isNew)
        {
            await ClassPlaces.Fill(db, sessions[0], ct);
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(sessions[0].Id));
    }
}
