namespace GymManagement.Api.Data.Entities;

public class ClassBooking : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int ClassSessionId { get; set; }
    public ClassSession ClassSession { get; set; } = null!;
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;
    public BookingStatus Status { get; set; }
    public DateTime BookedAt { get; set; } = DateTime.UtcNow;
}
