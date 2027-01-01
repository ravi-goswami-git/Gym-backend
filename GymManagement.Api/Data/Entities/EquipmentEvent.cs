namespace GymManagement.Api.Data.Entities;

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
