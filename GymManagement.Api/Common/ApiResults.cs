using GymManagement.Api.Data;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace GymManagement.Api.Common;

public record SavedResponse(int Id);

public static class ApiResults
{
    /// <summary>Returns the problem to show, or null when saved.</summary>
    internal static async Task<IResult?> Save(AppDbContext db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return null;
        }
        catch (DbUpdateException e) when (e.InnerException is MySqlException { Number: 1062 })
        {
            return Results.Problem("This name or email is already in use.", statusCode: 409);
        }
        catch (DbUpdateException e) when (e.InnerException is MySqlException { Number: 1452 })
        {
            return Results.Problem("Something you selected no longer exists. Reload the page and try again.", statusCode: 400);
        }
    }

    internal static IResult Invalid(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
