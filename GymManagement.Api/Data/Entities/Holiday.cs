namespace GymManagement.Api.Data.Entities;

/// <summary>A day when the gym is closed.</summary>
public class Holiday : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public DateOnly Date { get; set; }
    public required string Name { get; set; }
    public bool IsActive { get; set; } = true;
}
