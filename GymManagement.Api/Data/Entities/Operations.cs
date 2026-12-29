namespace GymManagement.Api.Data.Entities;

public enum EquipmentStatus { Working, UnderMaintenance, Retired }

public enum EquipmentEventKind { Added, Service, StatusChange }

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
    /// <summary>The status of the newest entry in the history.</summary>
    public EquipmentStatus Status { get; set; }
    public List<EquipmentEvent> History { get; set; } = [];
}

/// <summary>One entry in the history of a piece of equipment.</summary>
public class EquipmentEvent : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int EquipmentId { get; set; }
    public Equipment Equipment { get; set; } = null!;
    public EquipmentEventKind Kind { get; set; }
    public DateOnly HappenedOn { get; set; }
    /// <summary>The status from this entry on.</summary>
    public EquipmentStatus Status { get; set; }
    public string? Details { get; set; }
    public decimal? Cost { get; set; }
    public DateOnly? NextServiceOn { get; set; }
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
