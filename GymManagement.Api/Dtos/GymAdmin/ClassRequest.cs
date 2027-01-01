using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record ClassRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(200)] string? Description,
    int BranchId,
    bool IsActive);
