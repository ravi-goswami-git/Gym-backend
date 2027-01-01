namespace GymManagement.Api.Data.Entities;

public class Trainer : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    /// <summary>The trainer's login. Null when the trainer has none.</summary>
    public int? UserId { get; set; }
    public AppUser? User { get; set; }
    public required string FullName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Specialization { get; set; }
    public string? Qualifications { get; set; }
    public string? WorkingHours { get; set; }
    public decimal? MonthlySalary { get; set; }
    public DateOnly JoinedOn { get; set; }
    public bool IsActive { get; set; } = true;
}
