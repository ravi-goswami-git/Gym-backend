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
[Route("api/admin/staff")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Staff)]
public class StaffController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListStaff(CancellationToken ct) =>
        Results.Ok(await db.Employees.OrderBy(e => e.FullName).Select(e => new
        {
            e.Id, e.FullName, e.Job, e.BranchId, BranchName = e.Branch.Name, e.Phone, e.Email, e.Shift,
            e.MonthlySalary, e.JoinedOn, e.IsActive,
        }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveEmployee(int? id, EmployeeRequest request, CancellationToken ct)
    {
        var employee = id == null || id == 0
            ? db.Employees.Add(new Employee { FullName = "" }).Entity
            : await db.Employees.SingleOrDefaultAsync(e => e.Id == id, ct);
        if (employee == null)
        {
            return Results.NotFound();
        }

        employee.FullName = request.FullName.Trim();
        employee.Job = request.Job;
        employee.BranchId = request.BranchId;
        employee.Phone = request.Phone;
        employee.Email = request.Email;
        employee.Shift = request.Shift;
        employee.MonthlySalary = request.MonthlySalary;
        employee.JoinedOn = request.JoinedOn;
        employee.IsActive = request.IsActive;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(employee.Id));
    }
}
