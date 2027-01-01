namespace GymManagement.Api.Data.Entities;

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
