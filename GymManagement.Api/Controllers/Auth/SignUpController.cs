using GymManagement.Api.Auth;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.Controllers;

/// <summary>A gym owner registers the gym. Nobody can sign in to it until the Super Admin approves it,
/// which creates the gym's own database. Until then its few records wait in the main one.</summary>
[ApiController]
[Route("api/sign-up")]
[AllowAnonymous]
public class SignUpController(AppDbContext db, CurrentGym currentGym, IPasswordHasher<AppUser> hasher) : ControllerBase
{
    [HttpGet("plans")]
    public async Task<IResult> ListPlans(CancellationToken ct) =>
        Results.Ok(await db.PlatformPlans.Where(p => p.IsActive).OrderBy(p => p.MonthlyPrice)
            .Select(p => new { p.Id, p.Name, p.MonthlyPrice, p.MaxBranches, p.MaxMembers }).ToListAsync(ct));

    [HttpPost]
    [EnableRateLimiting(SharedLoginLimitAttribute.Policy)]
    [SharedLoginLimit]
    public async Task<IResult> RegisterGym(SignUpRequest request, CancellationToken ct)
    {
        if (!await db.PlatformPlans.AnyAsync(p => p.Id == request.PlatformPlanId && p.IsActive, ct))
        {
            return Invalid(nameof(request.PlatformPlanId), "Choose a plan that is on offer.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var gym = db.Gyms.Add(new Gym
        {
            Name = request.GymName.Trim(), Slug = await Tenants.NewSlug(request.GymName, db, ct), Email = request.Email.Trim(), Phone = request.Phone, Address = request.Address,
            PlatformPlanId = request.PlatformPlanId, IsActive = false, IsPending = true, IsTrial = true,
        }).Entity;
        await db.SaveChangesAsync(ct);

        currentGym.ActAs(gym.Id);
        db.Branches.Add(new Branch { Name = "Main branch", Address = request.Address, Phone = request.Phone });
        var owner = new AppUser
        {
            GymId = gym.Id, Role = UserRole.TenantAdmin,
            Email = request.Email.Trim(), FullName = request.OwnerName.Trim(), Phone = request.Phone,
        };
        owner.PasswordHash = hasher.HashPassword(owner, request.Password);
        db.Users.Add(owner);
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new { gym.Id, gym.Slug });
    }
}
