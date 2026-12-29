namespace GymManagement.Api.Data.Entities;

/// <summary>A record that belongs to exactly one gym. AppDbContext filters and guards these.</summary>
public interface IGymOwned
{
    int Id { get; }
    int GymId { get; set; }
}

public enum UserRole { SuperAdmin, Admin, User }

/// <summary>A part of the gym that an Admin can be given access to.</summary>
public enum AccessArea
{
    Branches, Members, Trainers, MembershipPlans, Payments, Attendance, Classes, Training, Equipment, Expenses, Reports, News,
}

/// <summary>Manage includes View.</summary>
public enum AccessLevel { View, Manage }

/// <summary>A named set of access that the Super Admin defines once and gives to Admins of any gym.</summary>
public class AdminRole
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public List<AdminRoleAccess> Access { get; set; } = [];
}

/// <summary>An area without a row is not accessible.</summary>
public class AdminRoleAccess
{
    public int AdminRoleId { get; set; }
    public AccessArea Area { get; set; }
    public AccessLevel Level { get; set; }
}

/// <summary>What a gym pays the platform owner for.</summary>
public class PlatformPlan
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal MonthlyPrice { get; set; }
    public int MaxBranches { get; set; }
    public int MaxMembers { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Gym
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    /// <summary>IANA name. Decides which calendar day "today" is for this gym.</summary>
    public string TimeZone { get; set; } = "Asia/Kolkata";
    public int PlatformPlanId { get; set; }
    public PlatformPlan PlatformPlan { get; set; } = null!;
    public DateOnly? PlanExpiresOn { get; set; }
    /// <summary>False means suspended: nobody in the gym can use the system.</summary>
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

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
