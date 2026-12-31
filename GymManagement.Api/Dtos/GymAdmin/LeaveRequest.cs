using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

/// <param name="Person">"E5" is employee 5 and "T5" is trainer 5.</param>
public record LeaveRequest(
    [Required, RegularExpression("^[ET][0-9]{1,9}$")] string Person,
    DateOnly FromDate,
    DateOnly ToDate,
    [MaxLength(200)] string? Reason,
    LeaveStatus Status);
