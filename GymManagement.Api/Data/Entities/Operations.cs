namespace GymManagement.Api.Data.Entities;

public enum EquipmentStatus { Working, UnderMaintenance, Retired }

public enum ExpenseCategory { Rent, Salary, Utilities, Equipment, Maintenance, Marketing, Other }

public class Equipment : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public required string Name { get; set; }
    public string? SerialNumber { get; set; }
    public DateOnly? PurchasedOn { get; set; }
    public decimal? PurchaseCost { get; set; }
    public EquipmentStatus Status { get; set; }
}

public class Expense : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    /// <summary>Null when the expense covers the whole gym.</summary>
    public int? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public ExpenseCategory Category { get; set; }
    public decimal Amount { get; set; }
    public DateOnly SpentOn { get; set; }
    public string? Description { get; set; }
}
