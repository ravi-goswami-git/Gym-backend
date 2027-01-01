namespace GymManagement.Api.Data.Entities;

public class Gym
{
    public int Id { get; set; }
    public required string Name { get; set; }
    /// <summary>The gym code people sign in with. It also names the gym's database, so it never changes. See Tenants.</summary>
    public string? Slug { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    /// <summary>IANA name. Decides which calendar day "today" is for this gym.</summary>
    public string TimeZone { get; set; } = "Asia/Kolkata";
    public int PlatformPlanId { get; set; }
    public PlatformPlan PlatformPlan { get; set; } = null!;
    public DateOnly? PlanExpiresOn { get; set; }
    /// <summary>Ends with the first payment to the platform.</summary>
    public bool IsTrial { get; set; }
    /// <summary>Signed up by itself and waits for the Super Admin. Such a gym is never active.</summary>
    public bool IsPending { get; set; }
    /// <summary>Added to a sale when no other tax is entered.</summary>
    public decimal TaxPercent { get; set; }
    public string InvoicePrefix { get; set; } = "INV";
    /// <summary>False means suspended: nobody in the gym can use the system.</summary>
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
