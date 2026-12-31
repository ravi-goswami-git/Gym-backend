using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record ExerciseRequest(
    DayOfWeek Day,
    [Required, MaxLength(200)] string Name,
    [Range(1, 100)] int Sets,
    [Range(1, 1000)] int Reps,
    [Range(0, 1000)] decimal? WeightKg);
