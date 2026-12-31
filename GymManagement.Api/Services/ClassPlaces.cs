using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Services;

/// <summary>Counts and gives out the places in a class session.</summary>
public static class ClassPlaces
{
    /// <summary>Gives free places to the waiting list, first come first served. Does nothing once the session has started.</summary>
    public static async Task Fill(AppDbContext db, ClassSession session, CancellationToken ct)
    {
        var free = session.Capacity - await Booked(db, session.Id, ct);
        if (free <= 0 || session.IsCancelled || session.StartsAt <= DateTime.UtcNow)
        {
            return;
        }

        var next = await db.ClassBookings.Where(b => b.ClassSessionId == session.Id && b.Status == BookingStatus.Waitlisted)
            .OrderBy(b => b.BookedAt).ThenBy(b => b.Id).Take(free).ToListAsync(ct);
        next.ForEach(b => b.Status = BookingStatus.Booked);
        await db.SaveChangesAsync(ct);
    }

    public static Task<int> Booked(AppDbContext db, int sessionId, CancellationToken ct) =>
        db.ClassBookings.CountAsync(b => b.ClassSessionId == sessionId
            && b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Waitlisted, ct);
}
