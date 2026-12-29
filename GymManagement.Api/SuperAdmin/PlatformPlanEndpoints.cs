using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.SuperAdmin;

public record PlanRequest(
    [Required, MaxLength(200)] string Name,
    [Range(0, 999_999_999)] decimal MonthlyPrice,
    [Range(1, int.MaxValue)] int MaxBranches,
    [Range(1, int.MaxValue)] int MaxMembers,
    bool IsActive);

public static class PlatformPlanEndpoints
{
    public static void MapPlatformPlans(this IEndpointRouteBuilder app)
    {
        app.MapGet("/plans", (AppDbContext db, CancellationToken ct) =>
            db.PlatformPlans.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct));
        app.MapPost("/plans", SavePlan);
        app.MapPut("/plans/{id:int}", SavePlan);
    }

    private static async Task<IResult> SavePlan(int? id, PlanRequest request, AppDbContext db, CancellationToken ct)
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
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(plan.Id));
    }
}
