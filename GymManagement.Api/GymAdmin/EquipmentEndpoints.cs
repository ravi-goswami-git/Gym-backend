using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.Amounts;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.GymAdmin;

public record EquipmentRequest(
    [Required, MaxLength(200)] string Name,
    int BranchId,
    [MaxLength(200)] string? SerialNumber,
    DateOnly? PurchasedOn,
    [Range(0, 999_999_999)] decimal? PurchaseCost,
    EquipmentStatus Status);

/// <param name="EquipmentId">Used when adding. An entry never moves to other equipment.</param>
public record ServiceRequest(
    int EquipmentId,
    DateOnly HappenedOn,
    [Required, MaxLength(1000)] string Details,
    [Range(0, 999_999_999)] decimal? Cost,
    EquipmentStatus Status,
    DateOnly? NextServiceOn);

public static class EquipmentEndpoints
{
    public static void MapEquipment(this IEndpointRouteBuilder app)
    {
        var equipment = app.Area(AccessArea.Equipment);
        equipment.MapGet("/equipment", (AppDbContext db, CancellationToken ct) =>
            db.Equipment.OrderBy(e => e.Name).Select(e => new
            {
                e.Id, e.Name, e.BranchId, BranchName = e.Branch.Name, e.SerialNumber, e.PurchasedOn, e.PurchaseCost, e.Status,
                LastServiceOn = e.History.Where(h => h.Kind == EquipmentEventKind.Service)
                    .Max(h => (DateOnly?)h.HappenedOn),
                NextServiceOn = e.History.Where(h => h.Kind == EquipmentEventKind.Service)
                    .OrderByDescending(h => h.HappenedOn).ThenByDescending(h => h.Id).Select(h => h.NextServiceOn).FirstOrDefault(),
            }).ToListAsync(ct));
        equipment.MapPost("/equipment", SaveEquipment);
        equipment.MapPut("/equipment/{id:int}", SaveEquipment);

        equipment.MapGet("/equipment-history", (int? equipmentId, AppDbContext db, CancellationToken ct) =>
            db.EquipmentEvents.Where(h => equipmentId == null || h.EquipmentId == equipmentId)
                .OrderByDescending(h => h.HappenedOn).ThenByDescending(h => h.Id).Take(GymAdminEndpoints.MaxRows).Select(h => new
                {
                    h.Id, h.EquipmentId, EquipmentName = h.Equipment.Name, h.Equipment.SerialNumber, h.Kind, h.HappenedOn, h.Status,
                    h.Details, h.Cost, h.NextServiceOn,
                }).ToListAsync(ct));
        equipment.MapPost("/equipment-history", SaveService);
        equipment.MapPut("/equipment-history/{id:int}", SaveService);
    }

    public static async Task<IResult> SaveEquipment(int? id, EquipmentRequest request, AppDbContext db, CancellationToken ct)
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

    public static async Task<IResult> SaveService(int? id, ServiceRequest request, AppDbContext db, CancellationToken ct)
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
