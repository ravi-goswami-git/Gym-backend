using System.Text.RegularExpressions;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace GymManagement.Api.Data;

/// <summary>
/// Every gym (tenant) has its own database, named after its slug: "iron-house" uses gym_management_iron_house.
/// The main database holds what belongs to the platform: the list of gyms, plans, gym payments and Super Admins.
/// All databases have the same tables, so one AppDbContext and one set of migrations serve them all.
/// </summary>
// shortcut: all databases are on one MySQL server, store a connection string per gym when they outgrow it.
public partial class Tenants(string mainConnection)
{
    private const int MaxSlug = 40;

    /// <summary>The website uses these as the first part of an address, where a gym has its slug.</summary>
    private static readonly string[] ReservedSlugs = ["super-admin", "sign-up", "api", "assets"];

    /// <summary>The main database when there is no slug.</summary>
    public string ConnectionFor(string? slug) =>
        new MySqlConnectionStringBuilder(mainConnection) { Database = DatabaseOf(slug) }.ConnectionString;

    public AppDbContext Open(string? slug = null, int? gymId = null) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseMySQL(ConnectionFor(slug)).Options, new FixedGym(gymId));

    /// <summary>"Iron House" gives "iron-house", or "iron-house-2" when that is taken. A slug never changes.</summary>
    public static async Task<string> NewSlug(string gymName, AppDbContext main, CancellationToken ct = default)
    {
        var name = NotInSlug().Replace(gymName.ToLowerInvariant(), "-").Trim('-');
        name = name.Length == 0 ? "gym" : name[..Math.Min(name.Length, MaxSlug - 5)].Trim('-');
        var slug = name;
        for (var number = 2; ReservedSlugs.Contains(slug) || await main.Gyms.AnyAsync(g => g.Slug == slug, ct); number++)
        {
            slug = $"{name}-{number}";
        }

        return slug;
    }

    /// <summary>
    /// Creates a gym's empty database, or the main one without a slug, or brings its tables up to date. Safe to repeat.
    /// It can take several seconds and cannot be cancelled, because MySQL cannot undo a half-made table.
    /// </summary>
    public async Task CreateDatabase(string? slug = null)
    {
        // Without pooling, because an idle pooled connection can keep the server-wide migration lock and block the next database.
        var connection = new MySqlConnectionStringBuilder(ConnectionFor(slug)) { Pooling = false }.ConnectionString;
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseMySQL(connection).Options, new FixedGym(null));
        await db.Database.MigrateAsync();
    }

    /// <summary>For startup. Updates every database. Gyms from before each had its own database get one here, with a copy of their data.</summary>
    public async Task PrepareAll()
    {
        await CreateDatabase();
        await using var main = Open();
        foreach (var gym in await main.Gyms.OrderBy(g => g.Id).ToListAsync())
        {
            if (gym.Slug == null)
            {
                gym.Slug = await NewSlug(gym.Name, main);
                await main.SaveChangesAsync();
            }

            if (!gym.IsPending)
            {
                await CreateDatabase(gym.Slug);
                await Copy(gym);
            }
        }
    }

    /// <summary>
    /// The first time, copies everything the main database holds for this gym. Later, only the gym and the plans,
    /// which the Super Admin changes there. Nothing is deleted from the main database.
    /// </summary>
#pragma warning disable EF1002, EF1003 // SQL cannot take names as parameters. These come from the model, a number and a slug.
    public async Task Copy(Gym gym, CancellationToken ct = default)
    {
        await using var main = Open();
        var target = DatabaseOf(gym.Slug);
        await using var transaction = await main.Database.BeginTransactionAsync(ct);
        // The tables are copied in any order, so links are complete only at the end.
        await main.Database.ExecuteSqlRawAsync("SET FOREIGN_KEY_CHECKS = 0", ct);
        try
        {
            var isNew = await main.Database.SqlQueryRaw<long>($"SELECT COUNT(*) AS Value FROM `{target}`.`Gyms`").SingleAsync(ct) == 0;
            if (isNew)
            {
                // The migrations add the access of Full Access. The main database may hold an edited one.
                await main.Database.ExecuteSqlRawAsync($"DELETE FROM `{target}`.`{main.Model.FindEntityType(typeof(AdminRoleAccess))!.GetTableName()}`", ct);
            }

            foreach (var entity in main.Model.GetEntityTypes())
            {
                var type = entity.ClrType;
                if (type == typeof(GymPayment) || (!isNew && type != typeof(Gym) && type != typeof(PlatformPlan)))
                {
                    continue;
                }

                var table = entity.GetTableName();
                var columns = entity.GetProperties().Select(p => $"`{p.GetColumnName()}`").ToList();
                var rows = type == typeof(Gym) ? $"Id = {gym.Id}" : entity.FindProperty("GymId") == null ? "TRUE" : $"GymId = {gym.Id}";
                await main.Database.ExecuteSqlRawAsync(
                    $"INSERT INTO `{target}`.`{table}` ({string.Join(", ", columns)}) SELECT {string.Join(", ", columns)} FROM `{table}` WHERE {rows} "
                    + $"ON DUPLICATE KEY UPDATE {string.Join(", ", columns.Select(c => $"{c} = VALUES({c})"))}", ct);
            }

            if (isNew)
            {
                // A gym from before tenant admins existed: its first Admin with Full Access becomes one.
                await main.Database.ExecuteSqlRawAsync(
                    $"UPDATE `{target}`.`Users` SET Role = 'TenantAdmin', AdminRoleId = NULL WHERE Id = (SELECT Id FROM "
                    + $"(SELECT MIN(Id) AS Id FROM `{target}`.`Users` WHERE Role = 'Admin' AND AdminRoleId = 1 AND IsActive) AS firstAdmin)", ct);
            }

            await transaction.CommitAsync(ct);
        }
        finally
        {
            await main.Database.ExecuteSqlRawAsync("SET FOREIGN_KEY_CHECKS = 1", CancellationToken.None);
        }
    }

#pragma warning restore EF1002, EF1003

    // A slug holds only a-z, 0-9 and -, so the name is safe inside SQL.
    private string DatabaseOf(string? slug)
    {
        var main = new MySqlConnectionStringBuilder(mainConnection).Database;
        return slug == null ? main : $"{main}_{slug.Replace('-', '_')}";
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotInSlug();
}
