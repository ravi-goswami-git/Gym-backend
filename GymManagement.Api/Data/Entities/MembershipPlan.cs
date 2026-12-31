namespace GymManagement.Api.Data.Entities;

public class MembershipPlan : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public int DurationMonths { get; set; }
    public decimal Price { get; set; }
    /// <summary>How many frozen days one membership can get back.</summary>
    public int FreezeDays { get; set; }
    public bool IsActive { get; set; } = true;
}
