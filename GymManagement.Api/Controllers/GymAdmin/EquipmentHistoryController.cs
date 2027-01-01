using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Filters;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;
using static GymManagement.Api.Common.Amounts;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/admin/equipment-history")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Equipment)]
public class EquipmentHistoryController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListHistory(int? equipmentId, CancellationToken ct) =>
        Results.Ok(await db.EquipmentEvents.Where(h => equipmentId == null || h.EquipmentId == equipmentId)
            .OrderByDescending(h => h.HappenedOn).ThenByDescending(h => h.Id).Take(GymAccess.MaxRows).Select(h => new
            {
                h.Id, h.EquipmentId, EquipmentName = h.Equipment.Name, h.Equipment.SerialNumber, h.Kind, h.HappenedOn, h.Status,
                h.Details, h.Cost, h.NextServiceOn,
            }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveService(int? id, ServiceRequest request, CancellationToken ct)
    {
        if (request.HappenedOn > (await GymClock.Load(db, ct)).Today)
        {
            return Invalid("HappenedOn", "The service date is in the future.");
        }

        if (request.NextServiceOn <= request.HappenedOn)
        {
            return Invalid("NextServiceOn", "The next service must be after this one.");
        }

        var isNew = id == null || id == 0;
        var item = await db.Equipment.Include(e => e.History).SingleOrDefaultAsync(e => isNew
            ? e.Id == request.EquipmentId
            : e.History.Any(h => h.Id == id && h.Kind == EquipmentEventKind.Service), ct);
        if (item == null)
        {
            return Results.NotFound();
        }

        var service = isNew ? new EquipmentEvent { Kind = EquipmentEventKind.Service } : item.History.Single(h => h.Id == id);
        if (isNew)
        {
            item.History.Add(service);
        }

        service.HappenedOn = request.HappenedOn;
        service.Details = request.Details.Trim();
        service.Cost = request.Cost is { } cost ? Money(cost) : null;
        service.Status = request.Status;
        service.NextServiceOn = request.NextServiceOn;
        // An older service entered late must not change the status of today. A new entry has no id yet and comes last.
        item.Status = item.History.OrderBy(h => h.HappenedOn).ThenBy(h => h.Id == 0 ? int.MaxValue : h.Id).Last().Status;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(service.Id));
    }
}
