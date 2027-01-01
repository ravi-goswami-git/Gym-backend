using System.ComponentModel.DataAnnotations;

namespace GymManagement.Api.Dtos;

public record MyLeaveRequest(DateOnly FromDate, DateOnly ToDate, [MaxLength(200)] string? Reason);
