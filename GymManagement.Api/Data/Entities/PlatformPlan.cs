namespace GymManagement.Api.Data.Entities;

/// <summary>What a gym pays the platform owner for.</summary>
public class PlatformPlan
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal MonthlyPrice { get; set; }
    /// <summary>Null when the plan is not sold for this period.</summary>
    public decimal? QuarterlyPrice { get; set; }
    public decimal? AnnualPrice { get; set; }
    public int MaxBranches { get; set; }
    public int MaxMembers { get; set; }
    public bool IsActive { get; set; } = true;
}
