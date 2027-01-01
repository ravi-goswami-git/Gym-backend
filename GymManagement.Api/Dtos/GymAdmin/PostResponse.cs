namespace GymManagement.Api.Dtos;

public record PostResponse(int Id, string Title, string? Body, bool HasImage, DateOnly? ForDate, DateTime PostedAt, bool IsActive);
