using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.GymAdmin;

public record ExerciseRequest(
    DayOfWeek Day,
    [Required, MaxLength(200)] string Name,
    [Range(1, 100)] int Sets,
    [Range(1, 1000)] int Reps,
    [Range(0, 1000)] decimal? WeightKg);

public record WorkoutRequest(
    int MemberId,
    int? TrainerId,
    [Required, MaxLength(200)] string Name,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    [MaxLength(2000)] string? Notes,
    [Required, MaxLength(100)] List<ExerciseRequest> Exercises);

public record MealRequest(
    [Required, MaxLength(200)] string Name,
    TimeOnly EatAt,
    [Required, MaxLength(1000)] string Items,
    [Range(0, 20_000)] int? Calories);

public record DietRequest(
    int MemberId,
    int? TrainerId,
    [Required, MaxLength(200)] string Name,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    [MaxLength(2000)] string? Notes,
    [Required, MaxLength(50)] List<MealRequest> Meals);

public static class TrainingEndpoints
{
    public static void MapTraining(this IEndpointRouteBuilder app)
    {
        var training = app.Area(AccessArea.Training);
        training.MapGet("/workouts", (AppDbContext db, CancellationToken ct) =>
            db.WorkoutPlans.OrderByDescending(w => w.StartsOn).Take(GymAdminEndpoints.MaxRows).Select(w => new
            {
                w.Id, w.MemberId, MemberName = w.Member.User.FullName, w.TrainerId, TrainerName = w.Trainer!.FullName,
                w.Name, w.StartsOn, w.EndsOn, w.Notes,
                Exercises = w.Exercises.OrderBy(e => e.SortOrder)
                    .Select(e => new { e.Day, e.Name, e.Sets, e.Reps, e.WeightKg }).ToList(),
            }).ToListAsync(ct));
        training.MapPost("/workouts", SaveWorkout);
        training.MapPut("/workouts/{id:int}", SaveWorkout);

        training.MapGet("/diets", (AppDbContext db, CancellationToken ct) =>
            db.DietPlans.OrderByDescending(d => d.StartsOn).Take(GymAdminEndpoints.MaxRows).Select(d => new
            {
                d.Id, d.MemberId, MemberName = d.Member.User.FullName, d.TrainerId, TrainerName = d.Trainer!.FullName,
                d.Name, d.StartsOn, d.EndsOn, d.Notes,
                Meals = d.Meals.OrderBy(m => m.EatAt).Select(m => new { m.Name, m.EatAt, m.Items, m.Calories }).ToList(),
            }).ToListAsync(ct));
        training.MapPost("/diets", SaveDiet);
        training.MapPut("/diets/{id:int}", SaveDiet);
    }

    private static async Task<IResult> SaveWorkout(int? id, WorkoutRequest request, AppDbContext db, CancellationToken ct)
    {
        if (request.EndsOn < request.StartsOn)
        {
            return EndsBeforeStart();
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

    private static async Task<IResult> SaveDiet(int? id, DietRequest request, AppDbContext db, CancellationToken ct)
    {
        if (request.EndsOn < request.StartsOn)
        {
            return EndsBeforeStart();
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
    private static IResult EndsBeforeStart() => Invalid("EndsOn", "The end date is before the start date.");
}
