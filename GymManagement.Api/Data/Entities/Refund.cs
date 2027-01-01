namespace GymManagement.Api.Data.Entities;

/// <summary>Money given back on an invoice. It does not make the invoice due again.</summary>
public class Refund : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public required string Reason { get; set; }
    public DateTime RefundedAt { get; set; }
    public int RefundedByUserId { get; set; }
    public AppUser RefundedByUser { get; set; } = null!;
}
