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
[Route("api/admin/news")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.News)]
public class NewsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListNews(CancellationToken ct) =>
        Results.Ok(await NewsList.Read(db, db.Posts, GymAccess.MaxRows, ct));

    [HttpGet("{id:int}/image")]
    public Task<IResult> GetImage(int id, CancellationToken ct) => NewsList.Image(db.Posts, id, ct);

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SavePost(int? id, PostRequest request, CancellationToken ct)
    {
        if (request.Image is { } bytes && !bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return Invalid("Image", "The picture must be a JPEG.");
        }

        var post = id == null || id == 0
            ? db.Posts.Add(new Post { Title = "" }).Entity
            : await db.Posts.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (post == null)
        {
            return Results.NotFound();
        }

        post.Title = request.Title.Trim();
        post.Body = request.Body;
        post.IsActive = request.IsActive;
        post.ForDate = request.ForDate;
        post.Image = request.Image ?? (request.RemoveImage ? null : post.Image);
        if (post.Image == null && string.IsNullOrWhiteSpace(post.Body))
        {
            return Invalid("Body", "Write some text or add a picture.");
        }

        return await Save(db, ct) ?? Results.Ok(new SavedResponse(post.Id));
    }
}
