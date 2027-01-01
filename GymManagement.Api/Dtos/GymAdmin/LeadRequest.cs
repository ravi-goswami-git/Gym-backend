using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

public record LeadRequest(
    [Required, MaxLength(200)] string FullName,
    [MaxLength(200)] string? Phone,
    [EmailAddress, MaxLength(200)] string? Email,
    int? BranchId,
    [MaxLength(200)] string? InterestedIn,
    LeadSource Source,
    LeadStatus Status,
    int? EmployeeId,
    DateOnly? FollowUpOn,
    [MaxLength(2000)] string? Notes,
    [MaxLength(200)] string? LostReason);
