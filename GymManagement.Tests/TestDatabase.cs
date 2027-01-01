using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Tests;

/// <summary>A new MySQL database for one test class, dropped afterwards.</summary>
public class TestDatabase : IAsyncLifetime
{
    public const string Password = "Correct-Horse-1";

    public string ConnectionString { get; } =
        (Environment.GetEnvironmentVariable("GYM_TEST_DB")
            ?? throw new InvalidOperationException("Set GYM_TEST_DB to a MySQL server, for example: Server=localhost;User=root;Password=..."))
        + $";Database=gym_test_{Guid.NewGuid().ToString("N")[..12]}";

    public Tenants Tenants => new(ConnectionString);

    public AppDbContext Open(int? gymId = null) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseMySQL(ConnectionString).Options, new FixedGym(gymId));

    public async Task InitializeAsync()
    {
        await Tenants.CreateDatabase();
    }

    public async Task DisposeAsync()
    {
        await using var db = Open();
        foreach (var slug in await db.Gyms.Where(g => g.Slug != null).Select(g => g.Slug).ToListAsync())
        {
            await using var tenant = Tenants.Open(slug);
            await tenant.Database.EnsureDeletedAsync();
        }

        await db.Database.EnsureDeletedAsync();
    }

    public async Task<Gym> AddGym()
    {
        await using var db = Open();
        var gym = new Gym
        {
            Name = $"Gym {Guid.NewGuid():N}",
            PlatformPlan = new PlatformPlan { Name = $"Plan {Guid.NewGuid():N}", MaxBranches = 5, MaxMembers = 500 },
        };
        db.Gyms.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    public async Task<AppUser> AddUser(UserRole role, int? gymId = null)
    {
        await using var db = Open();
        var user = new AppUser { Email = $"{Guid.NewGuid():N}@example.com", FullName = "Test Person", Role = role, GymId = gymId };
        user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public async Task<Member> AddMember(int gymId)
    {
        var user = await AddUser(UserRole.User, gymId);
        await using var db = Open(gymId);
        var member = new Member
        {
            UserId = user.Id,
            Branch = new Branch { Name = "Main" },
            MemberCode = Guid.NewGuid().ToString("N"),
            JoinedOn = new DateOnly(2026, 1, 1),
        };
        db.Members.Add(member);
        await db.SaveChangesAsync();
        return member;
    }
}
