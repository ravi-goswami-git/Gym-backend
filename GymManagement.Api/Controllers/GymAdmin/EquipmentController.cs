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

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/admin/equipment")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Equipment)]
public class EquipmentController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListEquipment(CancellationToken ct) =>
        Results.Ok(await db.Equipment.OrderBy(e => e.Name).Select(e => new
        {
            e.Id, e.Name, e.BranchId, BranchName = e.Branch.Name, e.SerialNumber, e.PurchasedOn, e.PurchaseCost, e.Status,
            LastServiceOn = e.History.Where(h => h.Kind == EquipmentEventKind.Service)
                .Max(h => (DateOnly?)h.HappenedOn),
            NextServiceOn = e.History.Where(h => h.Kind == EquipmentEventKind.Service)
                .OrderByDescending(h => h.HappenedOn).ThenByDescending(h => h.Id).Select(h => h.NextServiceOn).FirstOrDefault(),
        }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveEquipment(int? id, EquipmentRequest request, CancellationToken ct)
    {
        var item = id == null || id == 0
            ? db.Equipment.Add(new Equipment { Name = "" }).Entity
            : await db.Equipment.SingleOrDefaultAsync(e => e.Id == id, ct);
        if (item == null)
        {
            return Results.NotFound();
        }

        var today = (await GymClock.Load(db, ct)).Today;
        if (item.Id == 0)
        {
            var entered = request.PurchasedOn is { } bought && bought < today ? bought : today;
            item.History.Add(new EquipmentEvent { Kind = EquipmentEventKind.Added, HappenedOn = entered, Status = request.Status });
        }
        else if (item.Status != request.Status)
        {
            item.History.Add(new EquipmentEvent { Kind = EquipmentEventKind.StatusChange, HappenedOn = today, Status = request.Status });
        }

        item.Name = request.Name.Trim();
        item.BranchId = request.BranchId;
        item.SerialNumber = request.SerialNumber;
        item.PurchasedOn = request.PurchasedOn;
        item.PurchaseCost = request.PurchaseCost;
        item.Status = request.Status;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(item.Id));
    }
}
