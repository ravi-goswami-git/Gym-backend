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
[Route("api/admin/bookings")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Classes)]
public class BookingsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListBookings(DateOnly? day, CancellationToken ct)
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

    /// <summary>Books a place, or puts the member on the waiting list when the session is full.</summary>
    [HttpPost]
    public async Task<IResult> Book(BookingRequest request, CancellationToken ct)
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

        var day = DateOnly.FromDateTime((await GymClock.Load(db, ct)).Local(session.StartsAt));
        if (!await db.Memberships.AnyAsync(m => m.MemberId == request.MemberId && m.Status == MembershipStatus.Active
            && m.StartDate <= day && m.EndDate >= day, ct))
        {
            return Invalid(nameof(request.MemberId), $"This member has no active membership on {day:yyyy-MM-dd}.");
        }

        booking ??= db.ClassBookings.Add(new ClassBooking { ClassSessionId = session.Id, MemberId = request.MemberId }).Entity;
        booking.Status = await ClassPlaces.Booked(db, session.Id, ct) < session.Capacity ? BookingStatus.Booked : BookingStatus.Waitlisted;
        booking.BookedAt = DateTime.UtcNow;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(booking.Id));
    }

    /// <summary>A cancelled place goes to the first member on the waiting list.</summary>
    [HttpPut("{id:int}")]
    public async Task<IResult> UpdateBooking(int id, BookingStatusRequest request, CancellationToken ct)
    {
        if (request.Status == BookingStatus.Waitlisted)
        {
            return Invalid(nameof(request.Status), "A member joins the waiting list by booking a full session.");
        }

        await using var transaction = await db.LockGym(ct);
        var booking = await db.ClassBookings.Include(b => b.ClassSession).SingleOrDefaultAsync(b => b.Id == id, ct);
        if (booking == null)
        {
            return Results.NotFound();
        }

        if (booking.Status == BookingStatus.Cancelled && request.Status != BookingStatus.Cancelled)
        {
            return Results.Problem("This booking is cancelled. Add a new booking instead.", statusCode: 409);
        }

        if (booking.Status == BookingStatus.Waitlisted && request.Status != BookingStatus.Cancelled)
        {
            return Results.Problem("This member is on the waiting list and has no place yet.", statusCode: 409);
        }

        booking.Status = request.Status;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await ClassPlaces.Fill(db, booking.ClassSession, ct);

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(id));
    }
}
