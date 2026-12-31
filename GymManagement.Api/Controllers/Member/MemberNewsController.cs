using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymManagement.Api.Controllers;

/// <summary>For members and trainers.</summary>
[ApiController]
[Route("api/member/news")]
[Authorize(Roles = nameof(UserRole.User) + "," + nameof(UserRole.Trainer))]
public class MemberNewsController(AppDbContext db) : ControllerBase
{
    private const int ShownToMembers = 10;

    [HttpGet]
    public async Task<IResult> ListNews(CancellationToken ct) =>
        Results.Ok(await NewsList.Read(db, db.Posts.Where(p => p.IsActive), ShownToMembers, ct));

    [HttpGet("{id:int}/image")]
    public Task<IResult> GetImage(int id, CancellationToken ct) =>
        NewsList.Image(db.Posts.Where(p => p.IsActive), id, ct);
}
