using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/admin/expiring")]
[Authorize(Roles = GymAccess.AdminRoles)]
public class ExpiringController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListExpiring(CancellationToken ct)
    {
        var access = await GymAccess.AccessOf(User, db, ct);
        if (!access.ContainsKey(AccessArea.Members) && !access.ContainsKey(AccessArea.Payments))
        {
            return Results.Ok(Array.Empty<ExpiryResponse>());
        }

        var today = (await GymClock.Load(db, ct)).Today;
        return Results.Ok(await MembershipExpiry.Read(db.EndingSoon(today), today, ct));
    }
}
