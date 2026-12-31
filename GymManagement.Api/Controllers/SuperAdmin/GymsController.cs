using GymManagement.Api.Auth;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/super-admin/gyms")]
[Authorize(Roles = nameof(UserRole.SuperAdmin))]
public class GymsController(AppDbContext db, Tenants tenants, CurrentGym currentGym) : ControllerBase
{
    private const int TrialDays = 14;

    [HttpGet]
    public async Task<IResult> ListGyms(CancellationToken ct)
    {
        var gyms = await db.Gyms.OrderBy(g => g.Name).Select(g => new
            {
                g.Id, g.Slug, g.Name, g.Email, g.Phone, g.Address, g.TimeZone, g.PlatformPlanId,
                PlanName = g.PlatformPlan.Name, g.PlanExpiresOn, g.IsActive, g.IsTrial, g.IsPending,
                g.PlatformPlan.MonthlyPrice, g.PlatformPlan.MaxBranches, g.PlatformPlan.MaxMembers,
            }).ToListAsync(ct);

        // shortcut: opens every gym's database one by one, store the counts in the main one when there are hundreds of gyms.
        var counts = new Dictionary<int, (int Branches, int Members)>();
        foreach (var gym in gyms.Where(g => !g.IsPending))
        {
            await using var tenant = tenants.Open(gym.Slug, gym.Id);
            counts[gym.Id] = (await tenant.Branches.CountAsync(b => b.IsActive, ct), await tenant.Members.CountAsync(m => m.User.IsActive, ct));
        }

        return Results.Ok(gyms.Select(g => new
        {
            g.Id, g.Slug, g.Name, g.Email, g.Phone, g.Address, g.TimeZone, g.PlatformPlanId, g.PlanName, g.PlanExpiresOn,
            g.IsActive, g.IsTrial, g.IsPending, g.MonthlyPrice, g.MaxBranches, g.MaxMembers,
            Branches = counts.GetValueOrDefault(g.Id).Branches, Members = counts.GetValueOrDefault(g.Id).Members,
        }));
    }

    [HttpPost]
    public async Task<IResult> CreateGym(GymRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.FirstBranch))
        {
            return Invalid(nameof(request.FirstBranch), "Enter the name of the first branch.");
        }
        if (!KnownTimeZone(request))
        {
            return UnknownTimeZone();
        }

        // Before the gym is saved, so the list never shows a gym without a database.
        var slug = await Tenants.NewSlug(request.Name, db, ct);
        await tenants.CreateDatabase(slug);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var gym = db.Gyms.Add(new Gym { Name = "", Slug = slug }).Entity;
        Apply(request, gym);
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        currentGym.ActAs(gym.Id);
        db.Branches.Add(new Branch { Name = request.FirstBranch.Trim() });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await MoveToOwnDatabase(gym);
        return Results.Ok(new SavedResponse(gym.Id));
    }

    [HttpPut("{id:int}")]
    public async Task<IResult> UpdateGym(int id, GymRequest request, CancellationToken ct)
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

        var isApproved = gym.IsPending && request.IsActive;
        if (isApproved)
        {
            await tenants.CreateDatabase(gym.Slug!);
        }

        Apply(request, gym);
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        if (isApproved)
        {
            await MoveToOwnDatabase(gym);
        }
        else if (!gym.IsPending)
        {
            await tenants.Copy(gym, ct);
        }
        return Results.Ok(new SavedResponse(gym.Id));
    }

    /// <summary>
    /// Moves the first records of a new gym from the main database to its own one. Not cancelled when the browser closes.
    /// </summary>
    private async Task MoveToOwnDatabase(Gym gym)
    {
        await tenants.Copy(gym);
        await db.Branches.IgnoreQueryFilters().Where(b => b.GymId == gym.Id).ExecuteDeleteAsync();
        await db.Users.IgnoreQueryFilters().Where(u => u.GymId == gym.Id).ExecuteDeleteAsync();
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
        gym.IsTrial = request.IsTrial;
        // Activating a gym that signed up by itself approves it, and its trial starts now.
        if (gym.IsPending && gym.IsActive)
        {
            gym.IsPending = false;
            gym.PlanExpiresOn ??= DateOnly.FromDateTime(DateTime.UtcNow).AddDays(TrialDays);
        }
    }

    private static bool KnownTimeZone(GymRequest request) => TimeZoneInfo.TryFindSystemTimeZoneById(request.TimeZone, out _);

    private static IResult UnknownTimeZone() =>
        Invalid(nameof(GymRequest.TimeZone), "Unknown time zone. Use a name such as Asia/Kolkata.");
}
