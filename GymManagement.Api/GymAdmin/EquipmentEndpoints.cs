using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.GymAdmin;

public record EquipmentRequest(
    [Required, MaxLength(200)] string Name,
    int BranchId,
    [MaxLength(200)] string? SerialNumber,
    DateOnly? PurchasedOn,
    [Range(0, 999_999_999)] decimal? PurchaseCost,
    EquipmentStatus Status);

public static class EquipmentEndpoints
{
    public static void MapEquipment(this IEndpointRouteBuilder app)
    {
        var equipment = app.Area(AccessArea.Equipment);
        equipment.MapGet("/equipment", (AppDbContext db, CancellationToken ct) =>
            db.Equipment.OrderBy(e => e.Name).Select(e => new
            {
                e.Id, e.Name, e.BranchId, BranchName = e.Branch.Name, e.SerialNumber, e.PurchasedOn, e.PurchaseCost, e.Status,
            }).ToListAsync(ct));
        equipment.MapPost("/equipment", SaveEquipment);
        equipment.MapPut("/equipment/{id:int}", SaveEquipment);
    }

    private static async Task<IResult> SaveEquipment(int? id, EquipmentRequest request, AppDbContext db, CancellationToken ct)
    {
        var item = id == null || id == 0
            ? db.Equipment.Add(new Equipment { Name = "" }).Entity
            : await db.Equipment.SingleOrDefaultAsync(e => e.Id == id, ct);
        if (item == null)
        {
            return Results.NotFound();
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
