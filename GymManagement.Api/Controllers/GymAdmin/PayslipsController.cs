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
[Route("api/admin/payslips")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Staff)]
public class PayslipsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListPayslips(CancellationToken ct) =>
        Results.Ok(await db.Payslips.OrderByDescending(p => p.Month).ThenBy(p => p.Id).Take(GymAccess.MaxRows).Select(p => new
        {
            p.Id, p.Month, PersonName = p.EmployeeId != null ? p.Employee!.FullName : p.Trainer!.FullName,
            Job = p.EmployeeId != null ? p.Employee!.Job.ToString() : "Trainer",
            p.Basic, p.Extra, p.Deductions, Net = p.Basic + p.Extra - p.Deductions, p.PaidOn,
        }).ToListAsync(ct));

    /// <summary>Adds a payslip for everyone with a salary who has none for this month yet, so it is safe to repeat.</summary>
    [HttpPost]
    public async Task<IResult> PrepareMonth(PayrollRequest request, CancellationToken ct)
    {
        var month = new DateOnly(request.Month.Year, request.Month.Month, 1);
        if (month.Year < 2000 || month > (await GymClock.Load(db, ct)).Today)
        {
            return Invalid(nameof(request.Month), "Choose this month or an earlier one.");
        }

        await using var transaction = await db.LockGym(ct);
        var next = month.AddMonths(1);
        var employees = await db.Employees
            .Where(e => e.IsActive && e.MonthlySalary > 0 && e.JoinedOn < next && !db.Payslips.Any(p => p.EmployeeId == e.Id && p.Month == month))
            .Select(e => new Payslip { EmployeeId = e.Id, Basic = e.MonthlySalary!.Value }).ToListAsync(ct);
        var trainers = await db.Trainers
            .Where(t => t.IsActive && t.MonthlySalary > 0 && t.JoinedOn < next && !db.Payslips.Any(p => p.TrainerId == t.Id && p.Month == month))
            .Select(t => new Payslip { TrainerId = t.Id, Basic = t.MonthlySalary!.Value }).ToListAsync(ct);
        List<Payslip> payslips = [.. employees, .. trainers];
        if (payslips.Count == 0)
        {
            return Results.Problem("Everyone with a salary already has a payslip for this month.", statusCode: 409);
        }

        payslips.ForEach(p => p.Month = month);
        db.AddRange(payslips);
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new { Added = payslips.Count });
    }

    [HttpPut("{id:int}")]
    public async Task<IResult> SavePayslip(int id, PayslipRequest request, CancellationToken ct)
    {
        await using var transaction = await db.LockGym(ct);
        var payslip = await db.Payslips.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (payslip == null)
        {
            return Results.NotFound();
        }

        if (payslip.PaidOn != null)
        {
            return AlreadyPaid();
        }

        var (extra, deductions) = (Money(request.Extra), Money(request.Deductions));
        if (deductions > payslip.Basic + extra)
        {
            return Invalid(nameof(request.Deductions), "The deductions are more than the pay.");
        }

        payslip.Extra = extra;
        payslip.Deductions = deductions;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(id));
    }

    /// <summary>Also records the expense, so that reports include salaries.</summary>
    [HttpPut("{id:int}/pay")]
    public async Task<IResult> Pay(int id, PayRequest request, CancellationToken ct)
    {
        await using var transaction = await db.LockGym(ct);
        var payslip = await db.Payslips.Include(p => p.Employee).Include(p => p.Trainer).SingleOrDefaultAsync(p => p.Id == id, ct);
        if (payslip == null)
        {
            return Results.NotFound();
        }

        if (payslip.PaidOn != null)
        {
            return AlreadyPaid();
        }

        var today = (await GymClock.Load(db, ct)).Today;
        payslip.PaidOn = today;
        if (payslip.Basic + payslip.Extra - payslip.Deductions is var net and > 0)
        {
            db.Expenses.Add(new Expense
            {
                BranchId = payslip.Employee?.BranchId ?? payslip.Trainer?.BranchId, Category = ExpenseCategory.Salary, Amount = net,
                SpentOn = today, Method = request.Method, Vendor = payslip.Employee?.FullName ?? payslip.Trainer?.FullName,
                Description = $"Salary for {payslip.Month:yyyy-MM}",
            });
        }

        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(id));
    }

    private static IResult AlreadyPaid() => Results.Problem("This payslip is already paid.", statusCode: 409);
}
