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
[Route("api/admin/leaves")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Staff)]
public class LeavesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListLeaves(CancellationToken ct) =>
        Results.Ok(await db.Leaves.OrderByDescending(l => l.Status == LeaveStatus.Pending).ThenByDescending(l => l.FromDate)
            .Take(GymAccess.MaxRows).Select(l => new
            {
                l.Id, Person = l.EmployeeId != null ? "E" + l.EmployeeId : "T" + l.TrainerId,
                PersonName = l.EmployeeId != null ? l.Employee!.FullName : l.Trainer!.FullName,
                l.FromDate, l.ToDate, l.Reason, l.Status,
            }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveLeave(int? id, LeaveRequest request, CancellationToken ct)
    {
        if (request.ToDate < request.FromDate)
        {
            return Invalid(nameof(request.ToDate), "The last day is before the first day.");
        }

        var leave = id == null || id == 0
            ? db.Leaves.Add(new Leave()).Entity
            : await db.Leaves.SingleOrDefaultAsync(l => l.Id == id, ct);
        if (leave == null)
        {
            return Results.NotFound();
        }

        var personId = int.Parse(request.Person[1..]);
        leave.EmployeeId = request.Person[0] == 'E' ? personId : null;
        leave.TrainerId = request.Person[0] == 'T' ? personId : null;
        leave.FromDate = request.FromDate;
        leave.ToDate = request.ToDate;
        leave.Reason = request.Reason;
        leave.Status = request.Status;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(leave.Id));
    }
}
