namespace GymManagement.Api.Dtos;

/// <summary>What somebody should act on.</summary>
public record ToDo(int? UnpaidInvoices, int? FollowUps, int? LowStock, int? ServicesDue, int? LeaveRequests);
