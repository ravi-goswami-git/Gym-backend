namespace GymManagement.Api.Data.Entities;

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
