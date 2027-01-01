using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/member/membership")]
[Authorize(Roles = nameof(UserRole.User))]
public class MemberMembershipController(AppDbContext db) : ControllerBase
{
    /// <summary>The signed-in member's own membership, as a list that is empty when there is none.</summary>
    [HttpGet]
    public async Task<IResult> GetMembership(CancellationToken ct)
    {
        var id = User.UserId();
        var today = (await GymClock.Load(db, ct)).Today;
        return Results.Ok(await MembershipExpiry.Read(db.Latest().Where(m => m.Member.UserId == id), today, ct));
    }
}
