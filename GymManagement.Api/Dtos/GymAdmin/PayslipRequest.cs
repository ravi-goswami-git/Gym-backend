using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record PayslipRequest(
    [Range(0, 999_999_999)] decimal? Extra,
    [Range(0, 999_999_999)] decimal? Deductions);
