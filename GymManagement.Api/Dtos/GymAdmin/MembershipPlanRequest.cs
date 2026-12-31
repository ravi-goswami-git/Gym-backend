using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record MembershipPlanRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(200)] string? Description,
    [Range(1, 120)] int DurationMonths,
    [Range(0, 999_999_999)] decimal Price,
    [Range(0, 365)] int? FreezeDays,
    bool IsActive);
