using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

/// <param name="Quantity">Always positive, except for a correction, which may be either.</param>
public record StockRequest(
    int ProductId,
    StockChange Kind,
    [Range(-1_000_000, 1_000_000)] int Quantity,
    DateOnly HappenedOn,
    [MaxLength(200)] string? Note);
