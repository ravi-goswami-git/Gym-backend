namespace GymManagement.Api.Data.Entities;

/// <summary>A member who was turned away at the desk.</summary>
public class RefusedEntry : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public DateTime At { get; set; }
    public required string Reason { get; set; }
}
