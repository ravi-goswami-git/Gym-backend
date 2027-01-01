using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record BranchRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(200)] string? Address,
    [MaxLength(200)] string? Phone,
    bool IsActive);
