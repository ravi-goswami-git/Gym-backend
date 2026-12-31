using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Services;

public static class AuditList
{
    /// <summary>The newest records. An Admin sees the own gym, a Super Admin what happened on the platform itself.</summary>
    public static async Task<IResult> Read(AppDbContext db, CancellationToken ct)
    {
        var rows = await db.AuditLogs.OrderByDescending(a => a.Id).Take(GymAccess.MaxRows).Select(a => new
        {
            a.Id, a.At, a.Action, a.Record, a.RecordId, a.Details,
            UserName = db.Users.Where(u => u.Id == a.UserId).Select(u => u.FullName).FirstOrDefault(),
            Gym = db.Gyms.Where(g => g.Id == a.GymId).Select(g => new { g.Name, g.TimeZone }).FirstOrDefault(),
        }).ToListAsync(ct);
        return Results.Ok(rows.Select(a => new
        {
            // Without a gym the time is UTC, and the Z tells the browser so.
            a.Id, a.Action, a.Record, a.RecordId, a.Details, a.UserName, GymName = a.Gym?.Name,
            At = a.Gym == null ? a.At : new GymClock(TimeZoneInfo.FindSystemTimeZoneById(a.Gym.TimeZone)).Local(a.At),
        }));
    }
}
