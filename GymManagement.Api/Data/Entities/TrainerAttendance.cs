namespace GymManagement.Api.Data.Entities;

/// <summary>When a trainer came to work and left. The trainer records it.</summary>
public class TrainerAttendance : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int TrainerId { get; set; }
    public Trainer Trainer { get; set; } = null!;
    public DateTime CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }
}
