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
[Route("api/admin/expenses")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Expenses)]
public class ExpensesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListExpenses(CancellationToken ct) =>
        Results.Ok(await db.Expenses.OrderByDescending(e => e.SpentOn).ThenByDescending(e => e.Id).Take(GymAccess.MaxRows).Select(e => new
        {
            e.Id, e.BranchId, BranchName = e.Branch!.Name, e.Category, e.Amount, e.SpentOn, e.Description,
            e.Vendor, e.Method, e.Reference,
        }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveExpense(int? id, ExpenseRequest request, CancellationToken ct)
    {
        var expense = id == null || id == 0
            ? db.Expenses.Add(new Expense()).Entity
            : await db.Expenses.SingleOrDefaultAsync(e => e.Id == id, ct);
        if (expense == null)
        {
            return Results.NotFound();
        }

        expense.BranchId = request.BranchId;
        expense.Category = request.Category;
        expense.Amount = Money(request.Amount);
        expense.SpentOn = request.SpentOn;
        expense.Description = request.Description;
        expense.Vendor = request.Vendor;
        expense.Method = request.Method;
        expense.Reference = request.Reference;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(expense.Id));
    }
}
