using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

public record RefundRequest(
    int InvoiceId,
    [Range(0.01, 999_999_999)] decimal Amount,
    PaymentMethod Method,
    [Required, MaxLength(200)] string Reason);
