using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Database;

namespace PowerScheduler.Application.Features.Plugins.Services;

public sealed class PluginAvailabilityService : IPluginAvailabilityService
{
    private readonly AppDbContext _db;

    public PluginAvailabilityService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PluginAvailability> GetAsync(CancellationToken cancellationToken)
    {
        var disabled = await _db.Plugins
            .AsNoTracking()
            .Where(p => !p.Enabled)
            .Select(p => new { p.FactorKeys, p.SolverKeys })
            .ToListAsync(cancellationToken);

        return new PluginAvailability
        {
            DisabledFactorKeys = disabled.SelectMany(p => p.FactorKeys).ToHashSet(),
            DisabledSolverKeys = disabled.SelectMany(p => p.SolverKeys).ToHashSet()
        };
    }
}
