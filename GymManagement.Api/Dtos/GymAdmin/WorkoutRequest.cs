using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record WorkoutRequest(
    int MemberId,
    int? TrainerId,
    [Required, MaxLength(200)] string Name,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    [MaxLength(2000)] string? Notes,
    [Required, MaxLength(100)] List<ExerciseRequest> Exercises);
