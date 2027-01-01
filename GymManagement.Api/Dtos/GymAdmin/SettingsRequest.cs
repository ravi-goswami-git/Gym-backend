using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record SettingsRequest(
    [Required, MaxLength(200)] string Name,
    [EmailAddress, MaxLength(200)] string? Email,
    [MaxLength(200)] string? Phone,
    [MaxLength(200)] string? Address,
    [Range(0, 100)] decimal? TaxPercent,
    [Required, RegularExpression("^[A-Za-z0-9/-]{1,10}$", ErrorMessage = "Use up to 10 letters, digits, - or /.")] string InvoicePrefix);
