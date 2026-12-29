using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Auth;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.SuperAdmin;

/// <param name="FirstBranch">Used only when the gym is created.</param>
public record GymRequest(
    [Required, MaxLength(200)] string Name,
    [EmailAddress, MaxLength(200)] string? Email,
    [MaxLength(200)] string? Phone,
    [MaxLength(200)] string? Address,
    [Required, MaxLength(200)] string TimeZone,
    int PlatformPlanId,
    DateOnly? PlanExpiresOn,
    bool IsActive,
    [MaxLength(200)] string? FirstBranch);

public static class GymEndpoints
{
    public static void MapGyms(this IEndpointRouteBuilder app)
    {
        app.MapGet("/gyms", (AppDbContext db, CancellationToken ct) =>
            db.Gyms.OrderBy(g => g.Name).Select(g => new
            {
                g.Id, g.Name, g.Email, g.Phone, g.Address, g.TimeZone, g.PlatformPlanId,
                PlanName = g.PlatformPlan.Name, g.PlanExpiresOn, g.IsActive,
            }).ToListAsync(ct));
        app.MapPost("/gyms", CreateGym);
        app.MapPut("/gyms/{id:int}", UpdateGym);
    }

    private static async Task<IResult> CreateGym(GymRequest request, AppDbContext db, CurrentGym currentGym, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.FirstBranch))
        {
            return Invalid(nameof(request.FirstBranch), "Enter the name of the first branch.");
        }
        if (!KnownTimeZone(request))
        {
            return UnknownTimeZone();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var gym = db.Gyms.Add(new Gym { Name = "" }).Entity;
        Apply(request, gym);
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        currentGym.ActAs(gym.Id);
        db.Branches.Add(new Branch { Name = request.FirstBranch.Trim() });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(gym.Id));
    }

    private static async Task<IResult> UpdateGym(int id, GymRequest request, AppDbContext db, CancellationToken ct)
    {
        if (!KnownTimeZone(request))
        {
            return UnknownTimeZone();
        }

        var gym = await db.Gyms.SingleOrDefaultAsync(g => g.Id == id, ct);
        if (gym == null)
        {
            return Results.NotFound();
        }

        Apply(request, gym);
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(gym.Id));
    }

    private static void Apply(GymRequest request, Gym gym)
    {
        gym.Name = request.Name.Trim();
        gym.Email = request.Email;
        gym.Phone = request.Phone;
        gym.Address = request.Address;
        gym.TimeZone = request.TimeZone;
        gym.PlatformPlanId = request.PlatformPlanId;
        gym.PlanExpiresOn = request.PlanExpiresOn;
        gym.IsActive = request.IsActive;
    }

    private static bool KnownTimeZone(GymRequest request) => TimeZoneInfo.TryFindSystemTimeZoneById(request.TimeZone, out _);

    private static IResult UnknownTimeZone() =>
        Invalid(nameof(GymRequest.TimeZone), "Unknown time zone. Use a name such as Asia/Kolkata.");
}
