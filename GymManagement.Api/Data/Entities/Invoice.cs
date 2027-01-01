namespace GymManagement.Api.Data.Entities;

/// <summary>Whether an invoice is paid is worked out from its payments, not stored.</summary>
public class Invoice : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;
    public int? MembershipId { get; set; }
    public Membership? Membership { get; set; }
    /// <summary>Unique within the gym.</summary>
    public required string InvoiceNumber { get; set; }
    public DateOnly IssuedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public bool IsCancelled { get; set; }
}
