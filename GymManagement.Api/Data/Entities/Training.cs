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

public class DietPlan : IGymOwned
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
    public List<DietMeal> Meals { get; set; } = [];
}

public class DietMeal : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int DietPlanId { get; set; }
    public DietPlan DietPlan { get; set; } = null!;
    public required string Name { get; set; }
    public TimeOnly EatAt { get; set; }
    public required string Items { get; set; }
    public int? Calories { get; set; }
}

public class ProgressRecord : IGymOwned
{
    public int Id { get; set; }
    public int GymId { get; set; }
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;
    public DateOnly RecordedOn { get; set; }
    public decimal WeightKg { get; set; }
    public decimal? BodyFatPercent { get; set; }
    public decimal? ChestCm { get; set; }
    public decimal? WaistCm { get; set; }
    public decimal? HipCm { get; set; }
    public decimal? ArmCm { get; set; }
    public string? Notes { get; set; }
}
