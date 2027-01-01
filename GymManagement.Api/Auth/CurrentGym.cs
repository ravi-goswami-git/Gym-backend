using System.Security.Claims;
using GymManagement.Api.Data;

namespace GymManagement.Api.Auth;

public class CurrentGym(IHttpContextAccessor http) : ICurrentGym
{
    private int? actingGymId;
    private string? actingSlug;

    /// <summary>Sets the gym for the rest of this request. The slug counts only before the request opens a database.</summary>
    public void ActAs(int gymId, string? slug = null) => (actingGymId, actingSlug) = (gymId, slug);

    /// <summary>Decides which database the request uses. Null means the main one.</summary>
    public string? Slug => actingSlug ?? http.HttpContext?.User.FindFirstValue(Tokens.SlugClaim);

    public int? GymId => actingGymId ?? (int.TryParse(http.HttpContext?.User.FindFirstValue(Tokens.GymClaim), out var id) ? id : null);

    public int? UserId => int.TryParse(http.HttpContext?.User.FindFirstValue("sub"), out var id) ? id : null;
}
