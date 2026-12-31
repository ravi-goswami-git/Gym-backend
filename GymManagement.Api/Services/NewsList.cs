using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Services;

/// <summary>Reads posts and their pictures, for Admins, members and trainers.</summary>
public static class NewsList
{
    public static async Task<List<PostResponse>> Read(AppDbContext db, IQueryable<Post> posts, int most, CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        // By the date shown on the post: the chosen one, or else the day it was posted.
        var rows = await posts.OrderByDescending(p => p.ForDate ?? DateOnly.FromDateTime(p.PostedAt))
            .ThenByDescending(p => p.PostedAt).ThenByDescending(p => p.Id).Take(most)
            .Select(p => new { p.Id, p.Title, p.Body, HasImage = p.Image != null, p.ForDate, p.PostedAt, p.IsActive }).ToListAsync(ct);
        return rows.Select(p => new PostResponse(p.Id, p.Title, p.Body, p.HasImage, p.ForDate, clock.Local(p.PostedAt), p.IsActive)).ToList();
    }

    public static async Task<IResult> Image(IQueryable<Post> posts, int id, CancellationToken ct) =>
        await posts.Where(p => p.Id == id).Select(p => p.Image).SingleOrDefaultAsync(ct) is { } image
            ? Results.Bytes(image, "image/jpeg")
            : Results.NotFound();
}
