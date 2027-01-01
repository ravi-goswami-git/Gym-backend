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
[Route("api/admin/progress")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Training)]
public class ProgressController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListProgress(CancellationToken ct) =>
        Results.Ok(await db.ProgressRecords.OrderByDescending(p => p.RecordedOn).ThenByDescending(p => p.Id).Take(GymAccess.MaxRows).Select(p => new
        {
            p.Id, p.MemberId, MemberName = p.Member.User.FullName, p.RecordedOn, p.WeightKg, p.BodyFatPercent,
            p.ChestCm, p.WaistCm, p.HipCm, p.ArmCm, p.Notes,
        }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveProgress(int? id, ProgressRequest request, CancellationToken ct)
    {
        var record = id == null || id == 0
            ? db.ProgressRecords.Add(new ProgressRecord()).Entity
            : await db.ProgressRecords.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (record == null)
        {
            return Results.NotFound();
        }

        record.MemberId = request.MemberId;
        record.RecordedOn = request.RecordedOn;
        record.WeightKg = request.WeightKg;
        record.BodyFatPercent = request.BodyFatPercent;
        record.ChestCm = request.ChestCm;
        record.WaistCm = request.WaistCm;
        record.HipCm = request.HipCm;
        record.ArmCm = request.ArmCm;
        record.Notes = request.Notes;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(record.Id));
    }
}
