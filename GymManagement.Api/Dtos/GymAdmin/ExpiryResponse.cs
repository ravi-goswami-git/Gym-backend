using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

/// <param name="DaysLeft">0 on the last day, negative once it has ended.</param>
public record ExpiryResponse(int Id, string MemberName, string MemberCode, string? Phone, string PlanName, DateOnly EndsOn, int DaysLeft,
    MembershipStatus Status);
