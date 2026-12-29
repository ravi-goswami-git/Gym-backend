using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.GymAdmin;

/// <param name="Image">A new JPEG in base64. Null keeps the current one.</param>
public record PostRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(2000)] string? Body,
    bool IsActive,
    [MaxLength(2_000_000, ErrorMessage = "The picture is too large.")] byte[]? Image,
    bool RemoveImage,
    DateOnly? ForDate = null);

public record PostResponse(int Id, string Title, string? Body, bool HasImage, DateOnly? ForDate, DateTime PostedAt, bool IsActive);

public static class NewsEndpoints
{
    private const int ShownToMembers = 10;

    public static void MapNews(this IEndpointRouteBuilder app)
    {
        var news = app.Area(AccessArea.News);
        news.MapGet("/news", async (AppDbContext db, CancellationToken ct) =>
            Results.Ok(await Read(db, db.Posts, GymAdminEndpoints.MaxRows, ct)));
        news.MapGet("/news/{id:int}/image", (int id, AppDbContext db, CancellationToken ct) => Image(db.Posts, id, ct));
        news.MapPost("/news", SavePost);
        news.MapPut("/news/{id:int}", SavePost);
    }

    public static void MapMemberNews(this IEndpointRouteBuilder app)
    {
        var news = app.MapGroup("/api/member/news").RequireAuthorization(p => p.RequireRole(nameof(UserRole.User)));
        news.MapGet("", ForMember);
        news.MapGet("/{id:int}/image", ImageForMember);
    }

    public static async Task<IResult> ForMember(AppDbContext db, CancellationToken ct) =>
        Results.Ok(await Read(db, db.Posts.Where(p => p.IsActive), ShownToMembers, ct));

    public static Task<IResult> ImageForMember(int id, AppDbContext db, CancellationToken ct) =>
        Image(db.Posts.Where(p => p.IsActive), id, ct);

    private static async Task<List<PostResponse>> Read(AppDbContext db, IQueryable<Post> posts, int most, CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        // By the date shown on the post: the chosen one, or else the day it was posted.
        var rows = await posts.OrderByDescending(p => p.ForDate ?? DateOnly.FromDateTime(p.PostedAt))
            .ThenByDescending(p => p.PostedAt).ThenByDescending(p => p.Id).Take(most)
            .Select(p => new { p.Id, p.Title, p.Body, HasImage = p.Image != null, p.ForDate, p.PostedAt, p.IsActive }).ToListAsync(ct);
        return rows.Select(p => new PostResponse(p.Id, p.Title, p.Body, p.HasImage, p.ForDate, clock.Local(p.PostedAt), p.IsActive)).ToList();
    }

    private static async Task<IResult> Image(IQueryable<Post> posts, int id, CancellationToken ct) =>
        await posts.Where(p => p.Id == id).Select(p => p.Image).SingleOrDefaultAsync(ct) is { } image
            ? Results.Bytes(image, "image/jpeg")
            : Results.NotFound();

    public static async Task<IResult> SavePost(int? id, PostRequest request, AppDbContext db, CancellationToken ct)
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
