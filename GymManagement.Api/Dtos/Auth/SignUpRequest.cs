using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record SignUpRequest(
    [Required, MaxLength(200)] string GymName,
    [Required, MaxLength(200)] string OwnerName,
    [Required, EmailAddress, MaxLength(200)] string Email,
    [Required, MaxLength(200)] string Phone,
    [MaxLength(200)] string? Address,
    int PlatformPlanId,
    [Required, MinLength(8), MaxLength(128)] string Password);
