namespace GymManagement.Api.Data.Entities;

public class WorkoutExercise : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int WorkoutPlanId { get; set; }
    public WorkoutPlan WorkoutPlan { get; set; } = null!;
    public DayOfWeek Day { get; set; }
    public int SortOrder { get; set; }
    public required string Name { get; set; }
    public int Sets { get; set; }
    public int Reps { get; set; }
    public decimal? WeightKg { get; set; }
}
