using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

public record EquipmentRequest(
    [Required, MaxLength(200)] string Name,
    int BranchId,
    [MaxLength(200)] string? SerialNumber,
    DateOnly? PurchasedOn,
    [Range(0, 999_999_999)] decimal? PurchaseCost,
    EquipmentStatus Status);
