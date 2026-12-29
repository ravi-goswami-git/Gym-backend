namespace GymManagement.Api.Data.Entities;

public enum Gender { Male, Female, Other }

public class Branch : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public required string Name { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Trainer : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public required string FullName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Specialization { get; set; }
    public decimal? MonthlySalary { get; set; }
    public DateOnly JoinedOn { get; set; }
    public bool IsActive { get; set; } = true;
}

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
    public DateOnly JoinedOn { get; set; }
}

public class Attendance : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public DateTime CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }
}
