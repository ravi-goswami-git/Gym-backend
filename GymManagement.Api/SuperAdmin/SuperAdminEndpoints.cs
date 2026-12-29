using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.SuperAdmin;

public static class SuperAdminEndpoints
{
    public static void MapSuperAdmin(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/super-admin")
            .RequireAuthorization(p => p.RequireRole(nameof(UserRole.SuperAdmin)));
        group.MapPlatformPlans();
        group.MapGyms();
        group.MapRoles();
        group.MapAdmins();
    }
}
