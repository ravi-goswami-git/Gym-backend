using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Filters;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;
using static GymManagement.Api.Common.Amounts;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/admin/membership-plans")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.MembershipPlans)]
public class MembershipPlansController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListPlans(CancellationToken ct) =>
        Results.Ok(await db.MembershipPlans.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SavePlan(int? id, MembershipPlanRequest request, CancellationToken ct)
    {
        var plan = id == null || id == 0
            ? db.MembershipPlans.Add(new MembershipPlan { Name = "" }).Entity
            : await db.MembershipPlans.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (plan == null)
        {
            return Results.NotFound();
        }

        plan.Name = request.Name.Trim();
        plan.Description = request.Description;
        plan.DurationMonths = request.DurationMonths;
        plan.Price = Money(request.Price);
        plan.FreezeDays = request.FreezeDays ?? 0;
        plan.IsActive = request.IsActive;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(plan.Id));
    }
}
