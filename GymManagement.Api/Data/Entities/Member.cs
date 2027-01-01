namespace GymManagement.Api.Data.Entities;

/// <summary>A gym member's profile. Name, email and phone live on the linked login.</summary>
public class Member : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public int? TrainerId { get; set; }
    public Trainer? Trainer { get; set; }
    /// <summary>Human-readable number, unique within the gym.</summary>
    public required string MemberCode { get; set; }
    public Gender? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public decimal? HeightCm { get; set; }
    public string? Address { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string? MedicalNotes { get; set; }
    public string? FitnessGoal { get; set; }
    public string? PreferredTime { get; set; }
    public DateOnly JoinedOn { get; set; }
}
