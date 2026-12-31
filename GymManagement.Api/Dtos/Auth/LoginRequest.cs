using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

/// <param name="Gym">The gym's slug. Empty for a Super Admin.</param>
public record LoginRequest(
    [Required, EmailAddress, MaxLength(200)] string Email,
    [Required, MaxLength(128)] string Password,
    [MaxLength(200)] string? Gym);
