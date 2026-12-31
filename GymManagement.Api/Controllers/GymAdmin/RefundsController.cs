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
[Route("api/admin/refunds")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Payments)]
public class RefundsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListRefunds(CancellationToken ct)
    {
        var clock = await GymClock.Load(db, ct);
        var rows = await db.Refunds.OrderByDescending(r => r.Id).Take(GymAccess.MaxRows).Select(r => new
        {
            r.Id, r.Invoice.InvoiceNumber, MemberName = r.Invoice.Member.User.FullName, r.Amount, r.Method, r.Reason, r.RefundedAt,
            RefundedBy = r.RefundedByUser.FullName,
        }).ToListAsync(ct);
        return Results.Ok(rows.Select(r => new
        {
            r.Id, r.InvoiceNumber, r.MemberName, r.Amount, r.Method, r.Reason, RefundedAt = clock.Local(r.RefundedAt), r.RefundedBy,
        }));
    }

    [HttpPost]
    public async Task<IResult> GiveRefund(RefundRequest request, CancellationToken ct)
    {
        await using var transaction = await db.LockGym(ct);
        var amount = Money(request.Amount);
        var left = (await db.Payments.Where(p => p.InvoiceId == request.InvoiceId).SumAsync(p => (decimal?)p.Amount, ct) ?? 0)
            - (await db.Refunds.Where(r => r.InvoiceId == request.InvoiceId).SumAsync(r => (decimal?)r.Amount, ct) ?? 0);
        if (amount > left)
        {
            return Invalid(nameof(request.Amount), $"Only {left:0.00} can be refunded.");
        }

        var refund = db.Refunds.Add(new Refund
        {
            InvoiceId = request.InvoiceId, Amount = amount, Method = request.Method, Reason = request.Reason.Trim(),
            RefundedAt = DateTime.UtcNow, RefundedByUserId = User.UserId(),
        }).Entity;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(refund.Id));
    }
}
