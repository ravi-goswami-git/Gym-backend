using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.GymAdmin;

public record ClassRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(200)] string? Description,
    int BranchId,
    bool IsActive);

/// <param name="StartsAt">In the gym's own time.</param>
public record SessionRequest(
    int GymClassId,
    int TrainerId,
    DateTime StartsAt,
    [Range(5, 600)] int Minutes,
    [Range(1, 10_000)] int Capacity,
    bool IsCancelled);

public record BookingRequest(int ClassSessionId, int MemberId);

public record BookingStatusRequest(BookingStatus Status);

public static class ClassEndpoints
{
    public static void MapClasses(this IEndpointRouteBuilder app)
    {
        var classes = app.Area(AccessArea.Classes);
        classes.MapGet("/classes", (AppDbContext db, CancellationToken ct) =>
            db.GymClasses.OrderBy(c => c.Name)
                .Select(c => new { c.Id, c.Name, c.Description, c.BranchId, BranchName = c.Branch.Name, c.IsActive }).ToListAsync(ct));
        classes.MapPost("/classes", SaveClass);
        classes.MapPut("/classes/{id:int}", SaveClass);

        classes.MapGet("/sessions", ListSessions);
        classes.MapPost("/sessions", SaveSession);
        classes.MapPut("/sessions/{id:int}", SaveSession);

        classes.MapGet("/bookings", ListBookings);
        classes.MapPost("/bookings", Book);
        classes.MapPut("/bookings/{id:int}", UpdateBooking);
    }

    private static async Task<IResult> SaveClass(int? id, ClassRequest request, AppDbContext db, CancellationToken ct)
    {
        var gymClass = id == null || id == 0
            ? db.GymClasses.Add(new GymClass { Name = "" }).Entity
            : await db.GymClasses.SingleOrDefaultAsync(c => c.Id == id, ct);
        if (gymClass == null)
        {
            return Results.NotFound();
        }

        gymClass.Name = request.Name.Trim();
        gymClass.Description = request.Description;
        gymClass.BranchId = request.BranchId;
        gymClass.IsActive = request.IsActive;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(gymClass.Id));
    }

    private static async Task<IResult> ListSessions(AppDbContext db, CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        var rows = await db.ClassSessions.OrderByDescending(s => s.StartsAt).Take(GymAdminEndpoints.MaxRows).Select(s => new
        {
            s.Id, s.GymClassId, ClassName = s.GymClass.Name, s.TrainerId, TrainerName = s.Trainer.FullName,
            s.StartsAt, s.EndsAt, s.Capacity, s.IsCancelled,
            Booked = db.ClassBookings.Count(b => b.ClassSessionId == s.Id && b.Status != BookingStatus.Cancelled),
        }).ToListAsync(ct);
        return Results.Ok(rows.Select(s => new
        {
            s.Id, s.GymClassId, s.ClassName, s.TrainerId, s.TrainerName, StartsAt = clock.Local(s.StartsAt),
            Minutes = (int)(s.EndsAt - s.StartsAt).TotalMinutes, s.Capacity, s.IsCancelled, s.Booked,
        }));
    }

    private static async Task<IResult> SaveSession(int? id, SessionRequest request, AppDbContext db, CancellationToken ct)
    {
        if (request.StartsAt.Year is < 2000 or > 2200)
        {
            return Invalid(nameof(request.StartsAt), "Enter a valid start time.");
        }

        await using var transaction = await db.LockGym(ct);
        var session = id == null || id == 0
            ? db.ClassSessions.Add(new ClassSession()).Entity
            : await db.ClassSessions.SingleOrDefaultAsync(s => s.Id == id, ct);
        if (session == null)
        {
            return Results.NotFound();
        }

        if (id != null && id != 0 && await Booked(db, session.Id, ct) is var booked && booked > request.Capacity)
        {
            return Invalid(nameof(request.Capacity), $"{booked} members are already booked.");
        }

        session.GymClassId = request.GymClassId;
        session.TrainerId = request.TrainerId;
        session.StartsAt = (await GymClock.Load(db, ct)).Utc(request.StartsAt);
        session.EndsAt = session.StartsAt.AddMinutes(request.Minutes);
        session.Capacity = request.Capacity;
        session.IsCancelled = request.IsCancelled;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(session.Id));
    }

    private static async Task<IResult> ListBookings(DateOnly? day, AppDbContext db, CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        var date = day ?? clock.Today;
        if (date.Year is < 2000 or > 2200)
        {
            return Invalid(nameof(day), "Enter a valid day.");
        }

        var (from, to) = (clock.StartOf(date), clock.StartOf(date.AddDays(1)));
        var rows = await db.ClassBookings.Where(b => b.ClassSession.StartsAt >= from && b.ClassSession.StartsAt < to)
            .OrderBy(b => b.ClassSession.StartsAt).ThenBy(b => b.Member.User.FullName)
            .Select(b => new
            {
                b.Id, MemberName = b.Member.User.FullName, ClassName = b.ClassSession.GymClass.Name, b.ClassSession.StartsAt, b.Status,
            }).ToListAsync(ct);
        return Results.Ok(rows.Select(b => new { b.Id, b.MemberName, b.ClassName, StartsAt = clock.Local(b.StartsAt), b.Status }));
    }

    private static async Task<IResult> Book(BookingRequest request, AppDbContext db, CancellationToken ct)
    {
        await using var transaction = await db.LockGym(ct);
        var session = await db.ClassSessions.SingleOrDefaultAsync(s => s.Id == request.ClassSessionId && !s.IsCancelled, ct);
        if (session == null)
        {
            return Invalid(nameof(request.ClassSessionId), "Choose a session that is not cancelled.");
        }

        // One row per member and session, so booking again after a cancellation reuses it.
        var booking = await db.ClassBookings.SingleOrDefaultAsync(
            b => b.ClassSessionId == session.Id && b.MemberId == request.MemberId, ct);
        if (booking != null && booking.Status != BookingStatus.Cancelled)
        {
            return Results.Problem("This member is already booked.", statusCode: 409);
        }

        if (await Booked(db, session.Id, ct) >= session.Capacity)
        {
            return Results.Problem("This session is full.", statusCode: 409);
        }

        booking ??= db.ClassBookings.Add(new ClassBooking { ClassSessionId = session.Id, MemberId = request.MemberId }).Entity;
        booking.Status = BookingStatus.Booked;
        booking.BookedAt = DateTime.UtcNow;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(booking.Id));
    }

    private static async Task<IResult> UpdateBooking(int id, BookingStatusRequest request, AppDbContext db, CancellationToken ct)
    {
        await using var transaction = await db.LockGym(ct);
        var booking = await db.ClassBookings.SingleOrDefaultAsync(b => b.Id == id, ct);
        if (booking == null)
        {
            return Results.NotFound();
        }

        if (booking.Status == BookingStatus.Cancelled && request.Status != BookingStatus.Cancelled)
        {
            return Results.Problem("This booking is cancelled. Add a new booking instead.", statusCode: 409);
        }

        booking.Status = request.Status;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(id));
    }

    private static Task<int> Booked(AppDbContext db, int sessionId, CancellationToken ct) =>
        db.ClassBookings.CountAsync(b => b.ClassSessionId == sessionId && b.Status != BookingStatus.Cancelled, ct);
}
