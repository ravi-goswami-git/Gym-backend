using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

public record EmployeeRequest(
    [Required, MaxLength(200)] string FullName,
    StaffJob Job,
    int BranchId,
    [MaxLength(200)] string? Phone,
    [EmailAddress, MaxLength(200)] string? Email,
    [MaxLength(200)] string? Shift,
    [Range(0, 999_999_999)] decimal? MonthlySalary,
    DateOnly JoinedOn,
    bool IsActive);
