namespace GymManagement.Api.Data.Entities;

/// <summary>A login. GymId is null only for a Super Admin.</summary>
public class AppUser
{
    public int Id { get; set; }
    public int? GymId { get; set; }
    public Gym? Gym { get; set; }
    public UserRole Role { get; set; }
    public required string Email { get; set; }
    public string PasswordHash { get; set; } = "";
    public required string FullName { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>What an Admin may do. An Admin without one has no access; other roles never have one.</summary>
    public int? AdminRoleId { get; set; }
    public AdminRole? AdminRole { get; set; }
    /// <summary>True while the password is one that somebody else chose.</summary>
    public bool MustChangePassword { get; set; }
    /// <summary>Increase to invalidate every token already issued to this user.</summary>
    public int TokenVersion { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
