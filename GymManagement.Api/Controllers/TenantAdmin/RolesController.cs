using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/admin/roles")]
[Authorize(Roles = nameof(UserRole.TenantAdmin))]
public class RolesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListRoles(CancellationToken ct)
    {
        var roles = await db.AdminRoles.OrderBy(r => r.Name).Select(r => new
        {
            r.Id, r.Name, r.Description, Access = r.Access.ToList(),
            AdminCount = db.Users.Count(u => u.AdminRoleId == r.Id),
        }).ToListAsync(ct);
        return Results.Ok(roles.Select(r => new
        {
            r.Id, r.Name, r.Description, Access = r.Access.ToDictionary(a => a.Area, a => a.Level), r.AdminCount,
        }));
    }

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveRole(int? id, RoleRequest request, CancellationToken ct)
    {
        var role = id == null || id == 0
            ? db.AdminRoles.Add(new AdminRole { Name = "" }).Entity
            : await db.AdminRoles.Include(r => r.Access).SingleOrDefaultAsync(r => r.Id == id, ct);
        if (role == null)
        {
            return Results.NotFound();
        }

        role.Name = request.Name.Trim();
        role.Description = request.Description;
        db.RemoveRange(role.Access.Where(a => !request.Access.ContainsKey(a.Area)));
        foreach (var (area, level) in request.Access)
        {
            if (role.Access.Find(a => a.Area == area) is { } existing)
            {
                existing.Level = level;
            }
            else
            {
                role.Access.Add(new AdminRoleAccess { Area = area, Level = level });
            }
        }
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(role.Id));
    }
}
