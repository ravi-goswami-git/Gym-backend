using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

/// <param name="EquipmentId">Used when adding. An entry never moves to other equipment.</param>
public record ServiceRequest(
    int EquipmentId,
    DateOnly HappenedOn,
    [Required, MaxLength(1000)] string Details,
    [Range(0, 999_999_999)] decimal? Cost,
    EquipmentStatus Status,
    DateOnly? NextServiceOn);
