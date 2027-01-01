namespace GymManagement.Api.Data.Entities;

/// <summary>Belongs to an employee or a trainer, never both.</summary>
public class Leave : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public int? TrainerId { get; set; }
    public Trainer? Trainer { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string? Reason { get; set; }
    public LeaveStatus Status { get; set; }
}
