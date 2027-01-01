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
[Route("api/admin/stock")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Inventory)]
public class StockController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListStock(CancellationToken ct) =>
        Results.Ok(await db.StockMovements.OrderByDescending(m => m.HappenedOn).ThenByDescending(m => m.Id).Take(GymAccess.MaxRows)
            .Select(m => new { m.Id, ProductName = m.Product.Name, m.Kind, m.Quantity, m.HappenedOn, m.Note }).ToListAsync(ct));

    [HttpPost]
    public async Task<IResult> ChangeStock(StockRequest request, CancellationToken ct)
    {
        if (request.Quantity == 0 || (request.Quantity < 0 && request.Kind != StockChange.Correction))
        {
            return Invalid(nameof(request.Quantity), "Enter how many, as a number above 0. Only a correction can be negative.");
        }

        await using var transaction = await db.LockGym(ct);
        var change = request.Kind is StockChange.Sold or StockChange.Used ? -request.Quantity : request.Quantity;
        var stock = await db.StockMovements.Where(m => m.ProductId == request.ProductId).SumAsync(m => m.Quantity, ct);
        if (stock + change < 0)
        {
            return Invalid(nameof(request.Quantity), $"Only {stock} in stock.");
        }

        var movement = db.StockMovements.Add(new StockMovement
        {
            ProductId = request.ProductId, Kind = request.Kind, Quantity = change, HappenedOn = request.HappenedOn, Note = request.Note,
        }).Entity;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(movement.Id));
    }
}
