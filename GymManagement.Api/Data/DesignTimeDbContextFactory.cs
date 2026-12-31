using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GymManagement.Api.Data;

/// <summary>Lets "dotnet ef" build the model without secrets or a running database.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseMySQL("Server=localhost;Database=gym_management").Options, new FixedGym(null));
}
