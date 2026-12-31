namespace GymManagement.Api.Data.Entities;

/// <summary>Somebody who may become a member.</summary>
public class Lead : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public required string FullName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public int? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public string? InterestedIn { get; set; }
    public LeadSource Source { get; set; }
    public LeadStatus Status { get; set; }
    /// <summary>The colleague who looks after this lead.</summary>
    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    /// <summary>The next call, visit or trial.</summary>
    public DateOnly? FollowUpOn { get; set; }
    public string? Notes { get; set; }
    public string? LostReason { get; set; }
    /// <summary>The member this lead became.</summary>
    public int? MemberId { get; set; }
    public Member? Member { get; set; }
    public DateOnly CreatedOn { get; set; }
}
