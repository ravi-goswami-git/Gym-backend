namespace GymManagement.Api.Data.Entities;

public enum BookingStatus { Booked, Attended, NoShow, Cancelled }

public class GymClass : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public required string Name { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>One scheduled occurrence of a class.</summary>
public class ClassSession : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int GymClassId { get; set; }
    public GymClass GymClass { get; set; } = null!;
    public int TrainerId { get; set; }
    public Trainer Trainer { get; set; } = null!;
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public int Capacity { get; set; }
    public bool IsCancelled { get; set; }
}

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
