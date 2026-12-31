using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record PlanRequest(
    [Required, MaxLength(200)] string Name,
    [Range(0, 999_999_999)] decimal MonthlyPrice,
    [Range(1, int.MaxValue)] int MaxBranches,
    [Range(1, int.MaxValue)] int MaxMembers,
    bool IsActive,
    [Range(0, 999_999_999)] decimal? QuarterlyPrice,
    [Range(0, 999_999_999)] decimal? AnnualPrice);
