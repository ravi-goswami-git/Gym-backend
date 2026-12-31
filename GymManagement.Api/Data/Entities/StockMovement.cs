namespace GymManagement.Api.Data.Entities;

public class StockMovement : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public StockChange Kind { get; set; }
    /// <summary>Negative when stock leaves.</summary>
    public int Quantity { get; set; }
    public DateOnly HappenedOn { get; set; }
    public string? Note { get; set; }
}
