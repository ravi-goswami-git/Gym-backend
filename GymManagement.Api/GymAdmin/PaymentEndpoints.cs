using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;
using static GymManagement.Api.Common.Amounts;

namespace GymManagement.Api.GymAdmin;

public record PaymentRequest(
    int InvoiceId,
    [Range(0.01, 999_999_999)] decimal Amount,
    PaymentMethod Method,
    [MaxLength(200)] string? Reference);

public static class PaymentEndpoints
{
    public static void MapPayments(this IEndpointRouteBuilder app)
    {
        var payments = app.Area(AccessArea.Payments);
        payments.MapGet("/invoices", (AppDbContext db, CancellationToken ct) =>
            db.Invoices.Select(i => new
            {
                i.Id, i.InvoiceNumber, MemberName = i.Member.User.FullName, i.IssuedOn, i.Total, i.IsCancelled,
                Paid = db.Payments.Where(p => p.InvoiceId == i.Id).Sum(p => (decimal?)p.Amount) ?? 0,
            })
            // Unpaid first, so the row limit can only hide invoices that are settled.
            .OrderByDescending(i => !i.IsCancelled && i.Paid < i.Total).ThenByDescending(i => i.Id)
            .Take(GymAdminEndpoints.MaxRows).ToListAsync(ct));
        payments.MapPost("/payments", Pay);
        payments.MapPut("/invoices/{id:int}/cancel", CancelInvoice);
    }

    private static async Task<IResult> Pay(PaymentRequest request, ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        await using var transaction = await db.LockGym(ct);
        var invoice = await db.Invoices.SingleOrDefaultAsync(i => i.Id == request.InvoiceId, ct);
        if (invoice == null)
        {
            return Results.NotFound();
        }

        if (invoice.IsCancelled)
        {
            return Results.Problem("This invoice is cancelled.", statusCode: 409);
        }

        var amount = Money(request.Amount);
        var due = invoice.Total - (await db.Payments.Where(p => p.InvoiceId == invoice.Id).SumAsync(p => (decimal?)p.Amount, ct) ?? 0);
        if (amount > due)
        {
            return Invalid(nameof(request.Amount), $"Only {due:0.00} is still due.");
        }

        var payment = db.Payments.Add(new Payment
        {
            InvoiceId = invoice.Id, Amount = amount, Method = request.Method, Reference = request.Reference,
            PaidAt = DateTime.UtcNow, ReceivedByUserId = user.UserId(),
        }).Entity;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(payment.Id));
    }

    /// <summary>Also cancels the membership it was for, so that nobody trains on an invoice that will never be paid.</summary>
    public static async Task<IResult> CancelInvoice(int id, AppDbContext db, CancellationToken ct)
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
