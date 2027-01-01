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
[Route("api/admin/settings")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Settings)]
public class SettingsController(AppDbContext db, Tenants tenants) : ControllerBase
{
    /// <summary>A list of one, because the gym filter leaves only the Admin's own gym.</summary>
    [HttpGet]
    public async Task<IResult> GetSettings(CancellationToken ct) =>
        Results.Ok(await db.Gyms.Select(g => new
        {
            g.Id, g.Name, g.Email, g.Phone, g.Address, g.TaxPercent, g.InvoicePrefix, PlanName = g.PlatformPlan.Name, g.PlanExpiresOn, g.IsTrial,
            g.PlatformPlan.MaxBranches, g.PlatformPlan.MaxMembers,
            Branches = db.Branches.Count(b => b.IsActive), Members = db.Members.Count(m => m.User.IsActive),
        }).ToListAsync(ct));

    [HttpPut("{id:int}")]
    public async Task<IResult> SaveSettings(int id, SettingsRequest request, CancellationToken ct)
    {
        var gym = await db.Gyms.SingleOrDefaultAsync(g => g.Id == id, ct);
        if (gym == null)
        {
            return Results.NotFound();
        }

        gym.Name = request.Name.Trim();
        gym.Email = request.Email;
        gym.Phone = request.Phone;
        gym.Address = request.Address;
        gym.TaxPercent = request.TaxPercent ?? 0;
        gym.InvoicePrefix = request.InvoicePrefix;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        // The Super Admin's list of gyms is in the main database.
        await using var main = tenants.Open();
        await main.Gyms.Where(g => g.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(g => g.Name, gym.Name).SetProperty(g => g.Email, gym.Email).SetProperty(g => g.Phone, gym.Phone)
            .SetProperty(g => g.Address, gym.Address).SetProperty(g => g.TaxPercent, gym.TaxPercent)
            .SetProperty(g => g.InvoicePrefix, gym.InvoicePrefix), ct);
        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(gym.Id));
    }
}
