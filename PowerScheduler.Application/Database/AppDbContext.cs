using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Application.Database;

public sealed class AppDbContext : DbContext
{
    private readonly IClock _clock;

    public AppDbContext(DbContextOptions<AppDbContext> options, IClock clock)
        : base(options)
    {
        _clock = clock;
    }

    public DbSet<Region> Regions => Set<Region>();

    public DbSet<GridSector> GridSectors => Set<GridSector>();

    public DbSet<ConsumerQueue> ConsumerQueues => Set<ConsumerQueue>();

    public DbSet<Factor> Factors => Set<Factor>();

    public DbSet<FactorWeight> FactorWeights => Set<FactorWeight>();


    public DbSet<Schedule> Schedules => Set<Schedule>();

    public DbSet<ScheduleSlot> ScheduleSlots => Set<ScheduleSlot>();


    public DbSet<ScheduleCalculationJob> ScheduleCalculationJobs => Set<ScheduleCalculationJob>();

    public DbSet<Plugin> Plugins => Set<Plugin>();

    public DbSet<PluginSettingValue> PluginSettingValues => Set<PluginSettingValue>();

    public DbSet<SchedulerSettings> SchedulerSettings => Set<SchedulerSettings>();

    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(Entity).IsAssignableFrom(t.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyTimestamps()
    {
        var now = _clock.GetCurrentInstant();

        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.UpdatedAt = now;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Property(e => e.CreatedAt).IsModified = false;
                    break;
            }
        }
    }
}
