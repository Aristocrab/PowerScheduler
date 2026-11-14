using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using NodaTime;

namespace PowerScheduler.Application.Database;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(
                "Host=localhost;Database=powerschedulerdb;Username=postgres;Password=postgres",
                npgsql => npgsql.UseNodaTime())
            .Options;

        return new AppDbContext(options, SystemClock.Instance);
    }
}
