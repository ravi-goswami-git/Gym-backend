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
[Route("api/admin/workouts")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Training)]
public class WorkoutsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListWorkouts(CancellationToken ct) =>
        Results.Ok(await db.WorkoutPlans.OrderByDescending(w => w.StartsOn).Take(GymAccess.MaxRows).Select(w => new
        {
            w.Id, w.MemberId, MemberName = w.Member.User.FullName, w.TrainerId, TrainerName = w.Trainer!.FullName,
            w.Name, w.StartsOn, w.EndsOn, w.Notes,
            Exercises = w.Exercises.OrderBy(e => e.SortOrder)
                .Select(e => new { e.Day, e.Name, e.Sets, e.Reps, e.WeightKg }).ToList(),
        }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveWorkout(int? id, WorkoutRequest request, CancellationToken ct)
    {
        if (request.EndsOn < request.StartsOn)
        {
            return Invalid(nameof(request.EndsOn), "The end date is before the start date.");
        }

        var plan = id == null || id == 0
            ? db.WorkoutPlans.Add(new WorkoutPlan { Name = "" }).Entity
            : await db.WorkoutPlans.Include(w => w.Exercises).SingleOrDefaultAsync(w => w.Id == id, ct);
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
        db.RemoveRange(plan.Exercises.ToList());
        plan.Exercises.AddRange(request.Exercises.Select((e, i) => new WorkoutExercise
        {
            Day = e.Day, SortOrder = i, Name = e.Name.Trim(), Sets = e.Sets, Reps = e.Reps, WeightKg = e.WeightKg,
        }));
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(plan.Id));
    }
}
