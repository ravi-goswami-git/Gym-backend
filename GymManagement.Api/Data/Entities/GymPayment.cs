namespace GymManagement.Api.Data.Entities;

/// <summary>What a gym paid to the platform owner.</summary>
public class GymPayment
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public Gym Gym { get; set; } = null!;
    public BillingCycle Cycle { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public string? Reference { get; set; }
    public DateOnly PaidOn { get; set; }
    /// <summary>The gym's plan was extended to this day.</summary>
    public DateOnly PaidUntil { get; set; }
}
