using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Database;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Settings;

public static class SettingsDbContextExtensions
{
    /// <summary>
    /// Loads the single settings row, creating it with defaults on first use.
    /// </summary>
    public static async Task<SchedulerSettings> GetSettingsAsync(this AppDbContext db, CancellationToken cancellationToken)
    {
        var settings = await db.SchedulerSettings.OrderBy(s => s.Id).FirstOrDefaultAsync(cancellationToken);
        if (settings is not null)
        {
            return settings;
        }

        settings = SchedulerSettings.CreateDefault();
        db.SchedulerSettings.Add(settings);
        await db.SaveChangesAsync(cancellationToken);
        return settings;
    }
}
