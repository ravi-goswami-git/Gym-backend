using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

/// <param name="FirstBranch">Used only when the gym is created.</param>
public record GymRequest(
    [Required, MaxLength(200)] string Name,
    [EmailAddress, MaxLength(200)] string? Email,
    [MaxLength(200)] string? Phone,
    [MaxLength(200)] string? Address,
    [Required, MaxLength(200)] string TimeZone,
    int PlatformPlanId,
    DateOnly? PlanExpiresOn,
    bool IsActive,
    [MaxLength(200)] string? FirstBranch,
    bool IsTrial = false);
