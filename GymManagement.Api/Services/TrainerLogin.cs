using System.Security.Claims;
using GymManagement.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Services;

public static class TrainerLogin
{
    /// <summary>The trainer who is signed in.</summary>
    public static Task<int> TrainerId(ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var id = user.UserId();
        return db.Trainers.Where(t => t.UserId == id).Select(t => t.Id).SingleAsync(ct);
    }
}
