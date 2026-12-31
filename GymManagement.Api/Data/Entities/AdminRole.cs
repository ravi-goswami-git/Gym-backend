namespace GymManagement.Api.Data.Entities;

/// <summary>A named set of access that the tenant admin defines and gives to Admins of the gym.</summary>
public class AdminRole
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public List<AdminRoleAccess> Access { get; set; } = [];
}
