namespace GymManagement.Api.Dtos;

public record LoginResponse(string Token, DateTime ExpiresAt, UserResponse User);
