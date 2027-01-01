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
[Route("api/admin/classes")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Classes)]
public class ClassesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListClasses(CancellationToken ct) =>
        Results.Ok(await db.GymClasses.OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name, c.Description, c.BranchId, BranchName = c.Branch.Name, c.IsActive }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveClass(int? id, ClassRequest request, CancellationToken ct)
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
}
