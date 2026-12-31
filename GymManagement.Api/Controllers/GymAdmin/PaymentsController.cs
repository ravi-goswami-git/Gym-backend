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
[Route("api/admin/payments")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Payments)]
public class PaymentsController(AppDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<IResult> Pay(PaymentRequest request, CancellationToken ct)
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
            PaidAt = DateTime.UtcNow, ReceivedByUserId = User.UserId(),
        }).Entity;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(payment.Id));
    }
}
