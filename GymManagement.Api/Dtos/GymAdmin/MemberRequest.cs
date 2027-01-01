using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

/// <param name="LeadId">The lead that this new member was. It becomes converted.</param>
/// <param name="Password">A temporary password. Required for a new member; on an update, null keeps the current one.</param>
public record MemberRequest(
    [Required, MaxLength(200)] string FullName,
    [Required, EmailAddress, MaxLength(200)] string Email,
    [MaxLength(200)] string? Phone,
    int BranchId,
    int? TrainerId,
    Gender? Gender,
    DateOnly? DateOfBirth,
    [Range(30, 300)] decimal? HeightCm,
    [MaxLength(200)] string? Address,
    [MaxLength(200)] string? EmergencyContactName,
    [MaxLength(200)] string? EmergencyContactPhone,
    [MaxLength(2000)] string? MedicalNotes,
    DateOnly JoinedOn,
    bool IsActive,
    [MinLength(8), MaxLength(128)] string? Password,
    [MaxLength(200)] string? FitnessGoal,
    [MaxLength(200)] string? PreferredTime,
    int? LeadId);
