using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

/// <param name="AdminRoleId">What an Admin may do. Not used for a tenant admin, who may do everything in the gym.</param>
/// <param name="Password">A temporary password. Required for a new person; on an update, null keeps the current one.</param>
public record AdminRequest(
    [Required, MaxLength(200)] string FullName,
    [Required, EmailAddress, MaxLength(200)] string Email,
    [MaxLength(200)] string? Phone,
    int? AdminRoleId,
    bool IsActive,
    [MinLength(8), MaxLength(128)] string? Password);
