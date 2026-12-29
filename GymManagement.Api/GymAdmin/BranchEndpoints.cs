using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.GymAdmin;

public record BranchRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(200)] string? Address,
    [MaxLength(200)] string? Phone,
    bool IsActive);

public static class BranchEndpoints
{
    public static void MapBranches(this IEndpointRouteBuilder app)
    {
        var branches = app.Area(AccessArea.Branches);
        branches.MapGet("/branches", (AppDbContext db, CancellationToken ct) =>
            db.Branches.AsNoTracking().OrderBy(b => b.Name).ToListAsync(ct));
        branches.MapPost("/branches", SaveBranch);
        branches.MapPut("/branches/{id:int}", SaveBranch);
    }

    private static async Task<IResult> SaveBranch(int? id, BranchRequest request, AppDbContext db, CancellationToken ct)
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
