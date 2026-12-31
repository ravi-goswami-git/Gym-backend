namespace GymManagement.Api.Data.Entities;

/// <summary>A record that belongs to exactly one gym. AppDbContext filters and guards these.</summary>
public interface IGymOwned
{
    int Id { get; }
    int GymId { get; set; }
}
