using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record MealRequest(
    [Required, MaxLength(200)] string Name,
    TimeOnly EatAt,
    [Required, MaxLength(1000)] string Items,
    [Range(0, 20_000)] int? Calories);
