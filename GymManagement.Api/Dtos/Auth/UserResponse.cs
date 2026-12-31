using GymManagement.Api.Data.Entities;

namespace GymManagement.Api.Dtos;

public record UserResponse(int Id, string FullName, string Email, UserRole Role, int? GymId, string? GymName, string? GymSlug,
    bool MustChangePassword, Dictionary<AccessArea, AccessLevel>? Access);
