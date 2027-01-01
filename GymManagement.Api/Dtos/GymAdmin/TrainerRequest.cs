using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

/// <param name="Password">A temporary password. Gives the trainer a login, or replaces the password of the one they have.</param>
public record TrainerRequest(
    [Required, MaxLength(200)] string FullName,
    int BranchId,
    [EmailAddress, MaxLength(200)] string? Email,
    [MaxLength(200)] string? Phone,
    [MaxLength(200)] string? Specialization,
    [Range(0, 999_999_999)] decimal? MonthlySalary,
    DateOnly JoinedOn,
    bool IsActive,
    [MaxLength(200)] string? Qualifications,
    [MaxLength(200)] string? WorkingHours,
    [MinLength(8), MaxLength(128)] string? Password);
