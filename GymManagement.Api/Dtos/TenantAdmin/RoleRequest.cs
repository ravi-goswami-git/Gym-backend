using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

public record RoleRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(200)] string? Description,
    [Required] Dictionary<AccessArea, AccessLevel> Access);
