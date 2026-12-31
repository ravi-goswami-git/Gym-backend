using GymManagement.Api.Controllers;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Tests;

public class CancellationTests(TestDatabase database) : IClassFixture<TestDatabase>
{
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly End = new(2026, 12, 31);

    [Fact]
    public async Task Cancelling_an_unpaid_invoice_cancels_its_membership_for_good()
    {
        var invoice = await Sell(paid: 0);

        Assert.Equal(200, await CancelInvoice(invoice));
        Assert.Equal((MembershipStatus.Cancelled, true), await Read(invoice));

        Assert.Equal(400, await SetStatus(invoice, MembershipStatus.Active));
        Assert.Equal((MembershipStatus.Cancelled, true), await Read(invoice));
    }

    [Fact]
    public async Task Cancelling_an_unpaid_membership_cancels_its_invoice()
    {
        var invoice = await Sell(paid: 0);

        Assert.Equal(200, await SetStatus(invoice, MembershipStatus.Cancelled));
        Assert.Equal((MembershipStatus.Cancelled, true), await Read(invoice));
    }

    [Fact]
    public async Task An_invoice_with_a_payment_is_never_cancelled()
    {
        var invoice = await Sell(paid: 400);

        Assert.Equal(409, await CancelInvoice(invoice));
        Assert.Equal((MembershipStatus.Active, false), await Read(invoice));

        Assert.Equal(200, await SetStatus(invoice, MembershipStatus.Cancelled));
        Assert.Equal((MembershipStatus.Cancelled, false), await Read(invoice));

        Assert.Equal(200, await SetStatus(invoice, MembershipStatus.Active));
    }

    private async Task<Invoice> Sell(decimal paid)
    {
        var member = await database.AddMember((await database.AddGym()).Id);
        await using var db = database.Open(member.GymId);
        var invoice = new Invoice
        {
            MemberId = member.Id, InvoiceNumber = "INV-00001", IssuedOn = Start, DueOn = Start, Subtotal = 1000, Total = 1000,
            Membership = new Membership
            {
                MemberId = member.Id, StartDate = Start, EndDate = End, Price = 1000,
                MembershipPlan = new MembershipPlan { Name = "Yearly", DurationMonths = 12, Price = 1000 },
            },
        };
        db.Add(invoice);
        if (paid > 0)
        {
            db.Add(new Payment { Invoice = invoice, Amount = paid, PaidAt = DateTime.UtcNow, ReceivedByUserId = member.UserId });
        }

        await db.SaveChangesAsync();
        return invoice;
    }

    private async Task<int?> CancelInvoice(Invoice invoice)
    {
        await using var db = database.Open(invoice.GymId);
        return ((IStatusCodeHttpResult)await new InvoicesController(db).CancelInvoice(invoice.Id, default)).StatusCode;
    }

    private async Task<int?> SetStatus(Invoice invoice, MembershipStatus status)
    {
        await using var db = database.Open(invoice.GymId);
        return ((IStatusCodeHttpResult)await new MembershipsController(db).UpdateMembership(
            invoice.MembershipId!.Value, new MembershipRequest(End, status), default)).StatusCode;
    }

    private async Task<(MembershipStatus, bool)> Read(Invoice invoice)
    {
        await using var db = database.Open(invoice.GymId);
        var row = await db.Invoices.Include(i => i.Membership).SingleAsync(i => i.Id == invoice.Id);
        return (row.Membership!.Status, row.IsCancelled);
    }
}
