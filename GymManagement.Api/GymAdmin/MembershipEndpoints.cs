using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;
using static GymManagement.Api.Common.Amounts;

namespace GymManagement.Api.GymAdmin;

/// <param name="PaidNow">Money received at the desk. Empty or 0 leaves the invoice unpaid.</param>
public record SellRequest(
    int MemberId,
    int MembershipPlanId,
    DateOnly StartDate,
    [Range(0, 999_999_999)] decimal? Discount,
    [Range(0, 999_999_999)] decimal? Tax,
    [Range(0, 999_999_999)] decimal? PaidNow,
    PaymentMethod Method,
    [MaxLength(200)] string? Reference);

public record MembershipRequest(DateOnly EndDate, MembershipStatus Status);

public static class MembershipEndpoints
{
    public static void MapMemberships(this IEndpointRouteBuilder app)
    {
        var memberships = app.Area(AccessArea.Payments);
        memberships.MapGet("/memberships", (AppDbContext db, CancellationToken ct) =>
            db.Memberships.OrderByDescending(m => m.EndDate).Take(GymAdminEndpoints.MaxRows).Select(m => new
            {
                m.Id, MemberName = m.Member.User.FullName, m.Member.MemberCode, PlanName = m.MembershipPlan.Name,
                m.StartDate, m.EndDate, m.Price, m.Status,
            }).ToListAsync(ct));
        memberships.MapPost("/memberships", Sell);
        memberships.MapPut("/memberships/{id:int}", UpdateMembership);
    }

    /// <summary>Creates the membership, its invoice and the first payment together, or none of them.</summary>
    private static async Task<IResult> Sell(SellRequest request, ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        await using var transaction = await db.LockGym(ct);
        var plan = await db.MembershipPlans.SingleOrDefaultAsync(p => p.Id == request.MembershipPlanId && p.IsActive, ct);
        if (plan == null)
        {
            return Invalid(nameof(request.MembershipPlanId), "Choose a plan that is on sale.");
        }

        var (discount, tax, paid) = (Money(request.Discount), Money(request.Tax), Money(request.PaidNow));
        var total = plan.Price - discount + tax;
        if (discount > plan.Price)
        {
            return Invalid(nameof(request.Discount), "The discount is more than the price.");
        }

        if (paid > total)
        {
            return Invalid(nameof(request.PaidNow), $"The payment is more than the total of {total:0.00}.");
        }

        if (request.StartDate.Year is < 2000 or > 2200)
        {
            return Invalid(nameof(request.StartDate), "Enter a valid start date.");
        }

        var end = request.StartDate.AddMonths(plan.DurationMonths).AddDays(-1);
        if (await OverlapsUntil(db, request.MemberId, request.StartDate, end, 0, ct) is { } until)
        {
            return Invalid(nameof(request.StartDate),
                $"This member already has a membership until {until:yyyy-MM-dd}. Start the new one on {until.AddDays(1):yyyy-MM-dd}.");
        }

        var membership = new Membership
        {
            MemberId = request.MemberId, MembershipPlanId = plan.Id, StartDate = request.StartDate, EndDate = end, Price = plan.Price,
        };
        var today = (await GymClock.Load(db, ct)).Today;
        // Invoices are never deleted, so the count gives the next number.
        var number = await db.Invoices.CountAsync(ct) + 1;
        var invoice = new Invoice
        {
            MemberId = request.MemberId, Membership = membership, InvoiceNumber = $"INV-{number:D5}", IssuedOn = today, DueOn = today,
            Subtotal = plan.Price, Discount = discount, Tax = tax, Total = total,
        };
        db.Add(invoice);
        if (paid > 0)
        {
            db.Add(new Payment
            {
                Invoice = invoice, Amount = paid, Method = request.Method, Reference = request.Reference,
                PaidAt = DateTime.UtcNow, ReceivedByUserId = user.UserId(),
            });
        }

        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(membership.Id));
    }

    /// <summary>Cancelling also cancels the invoice when nothing was paid on it.</summary>
    public static async Task<IResult> UpdateMembership(int id, MembershipRequest request, AppDbContext db, CancellationToken ct)
    {
        await using var transaction = await db.LockGym(ct);
        var membership = await db.Memberships.SingleOrDefaultAsync(m => m.Id == id, ct);
        if (membership == null)
        {
            return Results.NotFound();
        }

        if (request.EndDate < membership.StartDate)
        {
            return Invalid(nameof(request.EndDate), "The end date is before the start date.");
        }

        if (request.Status != MembershipStatus.Cancelled
            && await OverlapsUntil(db, membership.MemberId, membership.StartDate, request.EndDate, id, ct) is { } until)
        {
            return Invalid(nameof(request.EndDate), $"This member has another membership in these dates, until {until:yyyy-MM-dd}.");
        }

        var invoice = await db.Invoices.SingleOrDefaultAsync(i => i.MembershipId == id, ct);
        if (request.Status == MembershipStatus.Cancelled)
        {
            if (invoice != null && !await db.Payments.AnyAsync(p => p.InvoiceId == invoice.Id, ct))
            {
                invoice.IsCancelled = true;
            }
        }
        else if (membership.Status == MembershipStatus.Cancelled && invoice is { IsCancelled: true })
        {
            return Invalid(nameof(request.Status), "The invoice of this membership is cancelled. Sell a new membership instead.");
        }

        membership.EndDate = request.EndDate;
        membership.Status = request.Status;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(id));
    }

    /// <summary>The last day of the member's other memberships that share a day with this period, or null when none do.</summary>
    private static Task<DateOnly?> OverlapsUntil(
        AppDbContext db, int memberId, DateOnly start, DateOnly end, int exceptId, CancellationToken ct) =>
        db.Memberships
            .Where(m => m.MemberId == memberId && m.Id != exceptId && m.Status != MembershipStatus.Cancelled
                && m.StartDate <= end && m.EndDate >= start)
            .Select(m => (DateOnly?)m.EndDate).MaxAsync(ct);
}
