namespace GymManagement.Api.Data.Entities;

public class WorkoutPlan : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;
    public int? TrainerId { get; set; }
    public Trainer? Trainer { get; set; }
    public required string Name { get; set; }
    public DateOnly StartsOn { get; set; }
    public DateOnly? EndsOn { get; set; }
    public string? Notes { get; set; }
    public List<WorkoutExercise> Exercises { get; set; } = [];
}
