namespace GymManagement.Api.Data.Entities;

public class Branch : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public required string Name { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
}
