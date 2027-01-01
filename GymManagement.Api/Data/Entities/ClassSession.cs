namespace GymManagement.Api.Data.Entities;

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
