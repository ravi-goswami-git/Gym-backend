using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/super-admin/plans")]
[Authorize(Roles = nameof(UserRole.SuperAdmin))]
public class PlatformPlansController(AppDbContext db, Tenants tenants) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListPlans(CancellationToken ct) =>
        Results.Ok(await db.PlatformPlans.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SavePlan(int? id, PlanRequest request, CancellationToken ct)
    {
        var plan = id == null || id == 0
            ? db.PlatformPlans.Add(new PlatformPlan { Name = "" }).Entity
            : await db.PlatformPlans.FindAsync([id], ct);
        if (plan == null)
        {
            return Results.NotFound();
        }

        plan.Name = request.Name.Trim();
        plan.MonthlyPrice = request.MonthlyPrice;
        plan.MaxBranches = request.MaxBranches;
        plan.MaxMembers = request.MaxMembers;
        plan.IsActive = request.IsActive;
        plan.QuarterlyPrice = request.QuarterlyPrice;
        plan.AnnualPrice = request.AnnualPrice;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        // Each gym's database has its own copy of the limits.
        foreach (var gym in await db.Gyms.Where(g => g.PlatformPlanId == plan.Id && !g.IsPending).ToListAsync(ct))
        {
            await tenants.Copy(gym, ct);
        }
        return Results.Ok(new SavedResponse(plan.Id));
    }
}
