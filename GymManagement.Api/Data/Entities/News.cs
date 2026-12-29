namespace GymManagement.Api.Data.Entities;

/// <summary>News or a poster that a gym shows to its members.</summary>
public class Post : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public required string Title { get; set; }
    public string? Body { get; set; }
    /// <summary>A JPEG. Kept in the database so that every copy of the API can serve it.</summary>
    public byte[]? Image { get; set; }
    /// <summary>The day the news is about, such as a holiday. It does not delay the post.</summary>
    public DateOnly? ForDate { get; set; }
    public DateTime PostedAt { get; set; } = DateTime.UtcNow;
    /// <summary>False hides it from members.</summary>
    public bool IsActive { get; set; } = true;
}
