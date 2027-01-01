using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;
using static GymManagement.Api.Common.Amounts;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/super-admin/payments")]
[Authorize(Roles = nameof(UserRole.SuperAdmin))]
public class GymPaymentsController(AppDbContext db, Tenants tenants) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListPayments(CancellationToken ct) =>
        Results.Ok(await db.GymPayments.OrderByDescending(p => p.Id).Take(500).Select(p => new
        {
            p.Id, GymName = p.Gym.Name, p.Cycle, p.Amount, p.Method, p.Reference, p.PaidOn, p.PaidUntil,
        }).ToListAsync(ct));

    /// <summary>Extends the gym's plan from its last paid day, or from today when that has passed.</summary>
    [HttpPost]
    public async Task<IResult> Pay(GymPaymentRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Holds the gym's row, so that two payments at once both extend the plan.
        await db.Gyms.Where(g => g.Id == request.GymId).ExecuteUpdateAsync(s => s.SetProperty(g => g.IsTrial, g => g.IsTrial), ct);
        var gym = await db.Gyms.Include(g => g.PlatformPlan).SingleOrDefaultAsync(g => g.Id == request.GymId && !g.IsPending, ct);
        if (gym == null)
        {
            return Invalid(nameof(request.GymId), "Choose a gym that is approved.");
        }

        var plan = gym.PlatformPlan;
        var price = request.Cycle switch
        {
            BillingCycle.Quarterly => plan.QuarterlyPrice,
            BillingCycle.Annual => plan.AnnualPrice,
            _ => plan.MonthlyPrice,
        };
        if ((request.Amount ?? price) is not { } amount)
        {
            return Invalid(nameof(request.Amount), $"{plan.Name} has no price for this period. Enter the amount.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var from = gym.PlanExpiresOn > today ? gym.PlanExpiresOn.Value : today;
        gym.PlanExpiresOn = from.AddMonths((int)request.Cycle);
        gym.IsTrial = false;
        var payment = db.GymPayments.Add(new GymPayment
        {
            GymId = gym.Id, Cycle = request.Cycle, Amount = Money(amount), Method = request.Method, Reference = request.Reference,
            PaidOn = today, PaidUntil = gym.PlanExpiresOn.Value,
        }).Entity;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        await tenants.Copy(gym, ct);
        return Results.Ok(new SavedResponse(payment.Id));
    }
}
