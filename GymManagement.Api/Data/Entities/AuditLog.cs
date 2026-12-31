namespace GymManagement.Api.Data.Entities;

/// <summary>Who changed what. AppDbContext writes these; nothing changes or deletes them.</summary>
public class AuditLog
{
    public int Id { get; set; }
    /// <summary>Null for records of the platform itself.</summary>
    public int? GymId { get; set; }
    public int? UserId { get; set; }
    public required string Action { get; set; }
    public required string Record { get; set; }
    public int? RecordId { get; set; }
    public string? Details { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}
