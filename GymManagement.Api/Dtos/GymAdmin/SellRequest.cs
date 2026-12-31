using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

/// <param name="Tax">Empty uses the gym's own tax rate.</param>
/// <param name="PaidNow">Money received at the desk. Empty or 0 leaves the invoice unpaid.</param>
public record SellRequest(
    int MemberId,
    int MembershipPlanId,
    DateOnly StartDate,
    [Range(0, 999_999_999)] decimal? Discount,
    [Range(0, 999_999_999)] decimal? Tax,
    [Range(0, 999_999_999)] decimal? PaidNow,
    PaymentMethod Method,
    [MaxLength(200)] string? Reference);
