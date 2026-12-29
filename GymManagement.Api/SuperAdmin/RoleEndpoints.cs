using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.SuperAdmin;

public record RoleRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(200)] string? Description,
    [Required] Dictionary<AccessArea, AccessLevel> Access);

public static class RoleEndpoints
{
    public static void MapRoles(this IEndpointRouteBuilder app)
    {
        app.MapGet("/roles", ListRoles);
        app.MapPost("/roles", SaveRole);
        app.MapPut("/roles/{id:int}", SaveRole);
    }

    private static async Task<IResult> ListRoles(AppDbContext db, CancellationToken ct)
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

    private static async Task<IResult> SaveRole(int? id, RoleRequest request, AppDbContext db, CancellationToken ct)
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
