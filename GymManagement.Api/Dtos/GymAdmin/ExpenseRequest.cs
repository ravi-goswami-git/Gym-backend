using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

public record ExpenseRequest(
    int? BranchId,
    ExpenseCategory Category,
    [Range(0.01, 999_999_999)] decimal Amount,
    DateOnly SpentOn,
    [MaxLength(200)] string? Description,
    [MaxLength(200)] string? Vendor,
    PaymentMethod? Method,
    [MaxLength(200)] string? Reference);
