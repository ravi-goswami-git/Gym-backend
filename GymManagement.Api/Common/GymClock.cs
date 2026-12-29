using GymManagement.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Common;

/// <summary>Converts between stored UTC and the gym's own wall-clock time, which is what the screens show.</summary>
public record GymClock(TimeZoneInfo Zone)
{
    public static async Task<GymClock> Load(AppDbContext db, CancellationToken ct) =>
        new(TimeZoneInfo.FindSystemTimeZoneById(await db.Gyms.Select(g => g.TimeZone).SingleAsync(ct)));

    public DateTime Now => Local(DateTime.UtcNow);
    public DateOnly Today => DateOnly.FromDateTime(Now);

    public DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Zone);

    public DateTime Utc(DateTime local)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        // The hour that daylight saving skips does not exist, so take the one after it.
        if (Zone.IsInvalidTime(local))
        {
            local = local.AddHours(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(local, Zone);
    }

    public DateTime StartOf(DateOnly day) => Utc(day.ToDateTime(TimeOnly.MinValue));
}
