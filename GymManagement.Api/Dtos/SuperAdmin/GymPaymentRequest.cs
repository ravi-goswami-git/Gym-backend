using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

/// <param name="Amount">Empty takes the price of the gym's plan.</param>
public record GymPaymentRequest(
    int GymId,
    BillingCycle Cycle,
    [Range(0, 999_999_999)] decimal? Amount,
    PaymentMethod Method,
    [MaxLength(200)] string? Reference);
