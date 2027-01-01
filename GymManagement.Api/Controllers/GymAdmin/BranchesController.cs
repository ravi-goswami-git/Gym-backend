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
[Route("api/admin/branches")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Branches)]
public class BranchesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListBranches(CancellationToken ct) =>
        Results.Ok(await db.Branches.AsNoTracking().OrderBy(b => b.Name).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveBranch(int? id, BranchRequest request, CancellationToken ct)
    {
        await using var transaction = await db.LockGym(ct);
        var branch = id == null || id == 0
            ? db.Branches.Add(new Branch { Name = "", IsActive = false }).Entity
            : await db.Branches.SingleOrDefaultAsync(b => b.Id == id, ct);
        if (branch == null)
        {
            return Results.NotFound();
        }

        if (request.IsActive && !branch.IsActive)
        {
            var max = await db.Gyms.Select(g => g.PlatformPlan.MaxBranches).SingleAsync(ct);
            if (await db.Branches.CountAsync(b => b.IsActive, ct) >= max)
            {
                return Results.Problem($"Your gym's plan allows {max} active branches.", statusCode: 409);
            }
        }

        branch.Name = request.Name.Trim();
        branch.Address = request.Address;
        branch.Phone = request.Phone;
        branch.IsActive = request.IsActive;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(branch.Id));
    }
}
