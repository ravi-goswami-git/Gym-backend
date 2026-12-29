namespace GymManagement.Api.Data.Entities;

/// <summary>Expiry is not a status: a membership has expired when EndDate is in the past.</summary>
public enum MembershipStatus { Active, Frozen, Cancelled }

public enum PaymentMethod { Cash, Card, Upi }

public class MembershipPlan : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public int DurationMonths { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Membership : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;
    public int MembershipPlanId { get; set; }
    public MembershipPlan MembershipPlan { get; set; } = null!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    /// <summary>Price when sold. Later changes to the plan do not affect it.</summary>
    public decimal Price { get; set; }
    public MembershipStatus Status { get; set; }
}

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

public class Payment : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public string? Reference { get; set; }
    public DateTime PaidAt { get; set; }
    public int ReceivedByUserId { get; set; }
    public AppUser ReceivedByUser { get; set; } = null!;
}
