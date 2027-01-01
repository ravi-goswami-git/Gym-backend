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
[Route("api/admin/holidays")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Staff)]
public class HolidaysController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListHolidays(CancellationToken ct) =>
        Results.Ok(await db.Holidays.OrderByDescending(h => h.Date).Take(GymAccess.MaxRows)
            .Select(h => new { h.Id, h.Date, h.Name, h.IsActive }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveHoliday(int? id, HolidayRequest request, CancellationToken ct)
    {
        var holiday = id == null || id == 0
            ? db.Holidays.Add(new Holiday { Name = "" }).Entity
            : await db.Holidays.SingleOrDefaultAsync(h => h.Id == id, ct);
        if (holiday == null)
        {
            return Results.NotFound();
        }

        holiday.Date = request.Date;
        holiday.Name = request.Name.Trim();
        holiday.IsActive = request.IsActive;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(holiday.Id));
    }
}
