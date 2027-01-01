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
[Route("api/admin/products")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Inventory)]
public class ProductsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListProducts(CancellationToken ct) =>
        Results.Ok(await db.Products.OrderBy(p => p.Name).Select(p => new
        {
            p.Id, p.Name, p.Category, p.Supplier, p.CostPrice, p.SalePrice, p.LowStockAt, p.IsActive,
            Stock = p.Movements.Sum(m => m.Quantity),
        }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveProduct(int? id, ProductRequest request, CancellationToken ct)
    {
        var product = id == null || id == 0
            ? db.Products.Add(new Product { Name = "" }).Entity
            : await db.Products.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (product == null)
        {
            return Results.NotFound();
        }

        product.Name = request.Name.Trim();
        product.Category = request.Category;
        product.Supplier = request.Supplier;
        product.CostPrice = Money(request.CostPrice);
        product.SalePrice = Money(request.SalePrice);
        product.LowStockAt = request.LowStockAt;
        product.IsActive = request.IsActive;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(product.Id));
    }
}
