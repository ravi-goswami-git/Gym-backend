using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record ProgressRequest(
    int MemberId,
    DateOnly RecordedOn,
    [Range(20, 500)] decimal WeightKg,
    [Range(1, 80)] decimal? BodyFatPercent,
    [Range(20, 300)] decimal? ChestCm,
    [Range(20, 300)] decimal? WaistCm,
    [Range(20, 300)] decimal? HipCm,
    [Range(5, 100)] decimal? ArmCm,
    [MaxLength(200)] string? Notes);
