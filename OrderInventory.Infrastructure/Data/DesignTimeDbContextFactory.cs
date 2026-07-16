using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OrderInventory.Infrastructure.Data;

/// <summary>
/// Lets the EF Core CLI (dotnet ef) build the context at design time without
/// booting the web host. Only used by tooling; the running app configures the
/// context from appsettings.json via dependency injection.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=OrderInventoryDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True")
            .Options;

        return new AppDbContext(options);
    }
}
