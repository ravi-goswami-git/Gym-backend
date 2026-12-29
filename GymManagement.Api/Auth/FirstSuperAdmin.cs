using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Auth;

public static class FirstSuperAdmin
{
    /// <summary>Creates the first Super Admin from SuperAdmin:Email and SuperAdmin:Password, if none exists.</summary>
    public static async Task EnsureAsync(IServiceProvider services, IConfiguration configuration)
    {
        var email = configuration["SuperAdmin:Email"]?.Trim();
        var password = configuration["SuperAdmin:Password"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            return;
        }

        var db = services.GetRequiredService<AppDbContext>();
        if (await db.Users.AnyAsync(u => u.Role == UserRole.SuperAdmin))
        {
            return;
        }

        if (password.Length < 8)
        {
            throw new InvalidOperationException("SuperAdmin:Password must have at least 8 characters.");
        }

        var user = new AppUser { Email = email, FullName = "Super Admin", Role = UserRole.SuperAdmin };
        user.PasswordHash = services.GetRequiredService<IPasswordHasher<AppUser>>().HashPassword(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }
}
