namespace GymManagement.Api.Data.Entities;

/// <summary>Somebody who works at the gym and is not a trainer.</summary>
public class Employee : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public required string FullName { get; set; }
    public StaffJob Job { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Shift { get; set; }
    public decimal? MonthlySalary { get; set; }
    public DateOnly JoinedOn { get; set; }
    public bool IsActive { get; set; } = true;
}
