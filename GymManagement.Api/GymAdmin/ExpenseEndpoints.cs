using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;
using static GymManagement.Api.Common.Amounts;

namespace GymManagement.Api.GymAdmin;

public record ExpenseRequest(
    int? BranchId,
    ExpenseCategory Category,
    [Range(0.01, 999_999_999)] decimal Amount,
    DateOnly SpentOn,
    [MaxLength(200)] string? Description);

public static class ExpenseEndpoints
{
    public static void MapExpenses(this IEndpointRouteBuilder app)
    {
        var expenses = app.Area(AccessArea.Expenses);
        expenses.MapGet("/expenses", (AppDbContext db, CancellationToken ct) =>
            db.Expenses.OrderByDescending(e => e.SpentOn).ThenByDescending(e => e.Id).Take(GymAdminEndpoints.MaxRows).Select(e => new
            {
                e.Id, e.BranchId, BranchName = e.Branch!.Name, e.Category, e.Amount, e.SpentOn, e.Description,
            }).ToListAsync(ct));
        expenses.MapPost("/expenses", SaveExpense);
        expenses.MapPut("/expenses/{id:int}", SaveExpense);
    }

    private static async Task<IResult> SaveExpense(int? id, ExpenseRequest request, AppDbContext db, CancellationToken ct)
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
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(expense.Id));
    }
}
