namespace GymManagement.Api.Data.Entities;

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
    /// <summary>The first day of the current freeze.</summary>
    public DateOnly? FrozenOn { get; set; }
    public string? FreezeReason { get; set; }
    /// <summary>Days already given back for earlier freezes.</summary>
    public int FrozenDays { get; set; }
}
