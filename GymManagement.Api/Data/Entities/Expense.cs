namespace GymManagement.Api.Data.Entities;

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
    public string? Vendor { get; set; }
    public PaymentMethod? Method { get; set; }
    public string? Reference { get; set; }
}
