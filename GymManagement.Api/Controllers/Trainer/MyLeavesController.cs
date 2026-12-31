using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.Controllers;

/// <summary>A signed-in trainer asks for leave and sees the answers.</summary>
[ApiController]
[Route("api/trainer/leaves")]
[Authorize(Roles = nameof(UserRole.Trainer))]
public class MyLeavesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListMyLeaves(CancellationToken ct)
    {
        var id = User.UserId();
        return Results.Ok(await db.Leaves.Where(l => l.Trainer!.UserId == id).OrderByDescending(l => l.FromDate).Take(GymAccess.MaxRows)
            .Select(l => new { l.Id, l.FromDate, l.ToDate, l.Reason, l.Status }).ToListAsync(ct));
    }

    /// <summary>Always starts as Pending. An Admin answers it under Staff, Leave.</summary>
    [HttpPost]
    public async Task<IResult> AskForLeave(MyLeaveRequest request, CancellationToken ct)
    {
        if (request.ToDate < request.FromDate)
        {
            return Invalid(nameof(request.ToDate), "The last day is before the first day.");
        }
        if (request.FromDate < (await GymClock.Load(db, ct)).Today)
        {
            return Invalid(nameof(request.FromDate), "Choose today or a later day.");
        }

        var leave = db.Leaves.Add(new Leave
        {
            TrainerId = await TrainerLogin.TrainerId(User, db, ct), FromDate = request.FromDate, ToDate = request.ToDate, Reason = request.Reason,
        }).Entity;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(leave.Id));
    }
}
