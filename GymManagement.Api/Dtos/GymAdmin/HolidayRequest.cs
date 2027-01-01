using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record HolidayRequest(DateOnly Date, [Required, MaxLength(200)] string Name, bool IsActive);
