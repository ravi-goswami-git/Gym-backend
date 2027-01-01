using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Controllers;

/// <summary>The Super Admin adds the tenant admins of one gym. They are saved in that gym's own database.</summary>
[ApiController]
[Route("api/super-admin/gyms/{gymId:int}/tenant-admins")]
[Authorize(Roles = nameof(UserRole.SuperAdmin))]
public class TenantAdminsController(AppDbContext db, Tenants tenants, IPasswordHasher<AppUser> hasher) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListTenantAdmins(int gymId, CancellationToken ct)
    {
        await using var gymDb = await OpenGym(gymId, ct);
        return gymDb == null ? Results.NotFound() : await GymPeople.ListPeople(UserRole.TenantAdmin, gymDb, ct);
    }

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveTenantAdmin(int gymId, int? id, AdminRequest request, CancellationToken ct)
    {
        await using var gymDb = await OpenGym(gymId, ct);
        return gymDb == null ? Results.NotFound() : await GymPeople.SavePerson(id, request, UserRole.TenantAdmin, gymDb, hasher, ct);
    }

    /// <summary>Null when there is no such gym, or it is not approved and so has no database yet.</summary>
    private async Task<AppDbContext?> OpenGym(int gymId, CancellationToken ct)
    {
        var slug = await db.Gyms.Where(g => g.Id == gymId && !g.IsPending).Select(g => g.Slug).SingleOrDefaultAsync(ct);
        return slug == null ? null : tenants.Open(slug, gymId);
    }
}
