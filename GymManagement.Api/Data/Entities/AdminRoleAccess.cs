namespace GymManagement.Api.Data.Entities;

/// <summary>An area without a row is not accessible.</summary>
public class AdminRoleAccess
{
    public int AdminRoleId { get; set; }
    public AccessArea Area { get; set; }
    public AccessLevel Level { get; set; }
}
