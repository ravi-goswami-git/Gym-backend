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
[Route("api/admin/diets")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Training)]
public class DietsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListDiets(CancellationToken ct) =>
        Results.Ok(await db.DietPlans.OrderByDescending(d => d.StartsOn).Take(GymAccess.MaxRows).Select(d => new
        {
            d.Id, d.MemberId, MemberName = d.Member.User.FullName, d.TrainerId, TrainerName = d.Trainer!.FullName,
            d.Name, d.StartsOn, d.EndsOn, d.Notes,
            Meals = d.Meals.OrderBy(m => m.EatAt).Select(m => new { m.Name, m.EatAt, m.Items, m.Calories }).ToList(),
        }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveDiet(int? id, DietRequest request, CancellationToken ct)
    {
        if (request.EndsOn < request.StartsOn)
        {
            return Invalid(nameof(request.EndsOn), "The end date is before the start date.");
        }

        var plan = id == null || id == 0
            ? db.DietPlans.Add(new DietPlan { Name = "" }).Entity
            : await db.DietPlans.Include(d => d.Meals).SingleOrDefaultAsync(d => d.Id == id, ct);
        if (plan == null)
        {
            return Results.NotFound();
        }

        plan.MemberId = request.MemberId;
        plan.TrainerId = request.TrainerId;
        plan.Name = request.Name.Trim();
        plan.StartsOn = request.StartsOn;
        plan.EndsOn = request.EndsOn;
        plan.Notes = request.Notes;
        db.RemoveRange(plan.Meals.ToList());
        plan.Meals.AddRange(request.Meals.Select(m => new DietMeal
        {
            Name = m.Name.Trim(), EatAt = m.EatAt, Items = m.Items.Trim(), Calories = m.Calories,
        }));
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(plan.Id));
    }
}
