using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Filters;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Controllers;

/// <summary>The attendance that trainers record themselves.</summary>
[ApiController]
[Route("api/admin/trainer-attendance")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Staff)]
public class TrainerAttendanceController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListTrainerAttendance(CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        var rows = await db.TrainerAttendances.OrderByDescending(a => a.Id).Take(GymAccess.MaxRows)
            .Select(a => new { a.Id, TrainerName = a.Trainer.FullName, a.CheckInAt, a.CheckOutAt }).ToListAsync(ct);
        return Results.Ok(rows.Select(a => new
        {
            a.Id, a.TrainerName, CheckInAt = clock.Local(a.CheckInAt),
            CheckOutAt = a.CheckOutAt == null ? (DateTime?)null : clock.Local(a.CheckOutAt.Value),
        }));
    }
}
