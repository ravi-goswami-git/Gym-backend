using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record ProductRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(200)] string? Category,
    [MaxLength(200)] string? Supplier,
    [Range(0, 999_999_999)] decimal? CostPrice,
    [Range(0, 999_999_999)] decimal? SalePrice,
    [Range(0, 1_000_000)] int LowStockAt,
    bool IsActive);
