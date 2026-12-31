namespace GymManagement.Api.Dtos;

public record TrendDay(DateOnly Day, int? CheckIns, int? NewMembers);
