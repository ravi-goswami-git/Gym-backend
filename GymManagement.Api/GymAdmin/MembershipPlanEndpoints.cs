using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;
using static GymManagement.Api.Common.Amounts;

namespace GymManagement.Api.GymAdmin;

public record MembershipPlanRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(200)] string? Description,
    [Range(1, 120)] int DurationMonths,
    [Range(0, 999_999_999)] decimal Price,
    bool IsActive);

public static class MembershipPlanEndpoints
{
    public static void MapMembershipPlans(this IEndpointRouteBuilder app)
    {
        var plans = app.Area(AccessArea.MembershipPlans);
        plans.MapGet("/membership-plans", (AppDbContext db, CancellationToken ct) =>
            db.MembershipPlans.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct));
        plans.MapPost("/membership-plans", SavePlan);
        plans.MapPut("/membership-plans/{id:int}", SavePlan);
    }

    private static async Task<IResult> SavePlan(int? id, MembershipPlanRequest request, AppDbContext db, CancellationToken ct)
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
        plan.IsActive = request.IsActive;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(plan.Id));
    }
}
