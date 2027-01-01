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
[Route("api/admin/invoices")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Payments)]
public class InvoicesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListInvoices(CancellationToken ct) =>
        Results.Ok(await db.Invoices.Select(i => new
        {
            i.Id, i.InvoiceNumber, MemberName = i.Member.User.FullName, i.IssuedOn, i.Total, i.IsCancelled,
            Paid = db.Payments.Where(p => p.InvoiceId == i.Id).Sum(p => (decimal?)p.Amount) ?? 0,
            Refunded = db.Refunds.Where(r => r.InvoiceId == i.Id).Sum(r => (decimal?)r.Amount) ?? 0,
        })
        // Unpaid first, so the row limit can only hide invoices that are settled.
        .OrderByDescending(i => !i.IsCancelled && i.Paid < i.Total).ThenByDescending(i => i.Id)
        .Take(GymAccess.MaxRows).ToListAsync(ct));

    /// <summary>Also cancels the membership it was for, so that nobody trains on an invoice that will never be paid.</summary>
    [HttpPut("{id:int}/cancel")]
    public async Task<IResult> CancelInvoice(int id, CancellationToken ct)
    {
        await using var transaction = await db.LockGym(ct);
        var invoice = await db.Invoices.Include(i => i.Membership).SingleOrDefaultAsync(i => i.Id == id, ct);
        if (invoice == null)
        {
            return Results.NotFound();
        }

        if (await db.Payments.AnyAsync(p => p.InvoiceId == id, ct))
        {
            return Results.Problem("This invoice has payments, so it cannot be cancelled.", statusCode: 409);
        }

        invoice.IsCancelled = true;
        if (invoice.Membership != null)
        {
            invoice.Membership.Status = MembershipStatus.Cancelled;
        }

        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(id));
    }
}
