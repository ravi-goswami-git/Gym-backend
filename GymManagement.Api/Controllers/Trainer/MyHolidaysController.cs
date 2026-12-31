using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/trainer/holidays")]
[Authorize(Roles = nameof(UserRole.Trainer))]
public class MyHolidaysController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListHolidays(CancellationToken ct)
    {
        var today = (await GymClock.Load(db, ct)).Today;
        return Results.Ok(await db.Holidays.Where(h => h.IsActive && h.Date >= today).OrderBy(h => h.Date)
            .Select(h => new { h.Id, h.Date, h.Name }).ToListAsync(ct));
    }
}
