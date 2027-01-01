namespace GymManagement.Api.Data.Entities;

/// <summary>One month's pay of an employee or a trainer, never both.</summary>
public class Payslip : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public int? TrainerId { get; set; }
    public Trainer? Trainer { get; set; }
    /// <summary>The first day of the month.</summary>
    public DateOnly Month { get; set; }
    public decimal Basic { get; set; }
    /// <summary>Allowances, commission and incentives.</summary>
    public decimal Extra { get; set; }
    public decimal Deductions { get; set; }
    /// <summary>Null until it is paid. After that it cannot change.</summary>
    public DateOnly? PaidOn { get; set; }
}
