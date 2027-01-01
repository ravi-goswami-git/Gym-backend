namespace GymManagement.Api.Data.Entities;

/// <summary>Something the gym sells or uses up. Its stock is the sum of its movements, not stored.</summary>
public class Product : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public required string Name { get; set; }
    public string? Category { get; set; }
    public string? Supplier { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SalePrice { get; set; }
    /// <summary>At this many or fewer it is reported as low.</summary>
    public int LowStockAt { get; set; }
    public bool IsActive { get; set; } = true;
    public List<StockMovement> Movements { get; set; } = [];
}
