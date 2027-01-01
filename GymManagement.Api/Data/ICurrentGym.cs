namespace GymManagement.Api.Data;

/// <summary>The signed-in user's gym. Null for a Super Admin or when nobody is signed in.</summary>
public interface ICurrentGym
{
    int? GymId { get; }
    int? UserId => null;
}
