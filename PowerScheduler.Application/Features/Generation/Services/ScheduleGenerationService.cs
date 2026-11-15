using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Calculations.Interfaces;
using PowerScheduler.Application.Features.Settings;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Generation.Services;

public sealed class ScheduleGenerationService : IScheduleGenerationService
{
    private readonly AppDbContext _db;
    private readonly ICalculationQueue _queue;

    public ScheduleGenerationService(AppDbContext db, ICalculationQueue queue)
    {
        _db = db;
        _queue = queue;
    }

    public Task<int> RequestAsync(Guid? regionId, CancellationToken cancellationToken) =>
        QueueAsync(regionId, cancellationToken);

    public async Task<int> RequestAutomaticAsync(Guid? regionId, CancellationToken cancellationToken)
    {
        var settings = await _db.GetSettingsAsync(cancellationToken);
        return settings.AutoGenerationEnabled ? await QueueAsync(regionId, cancellationToken) : 0;
    }

    private async Task<int> QueueAsync(Guid? regionId, CancellationToken cancellationToken)
    {
        var regionIds = await _db.Regions
            .AsNoTracking()
            .Where(r => r.CapacityMw != null && (regionId == null || r.Id == regionId))
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        if (regionIds.Count == 0)
        {
            return 0;
        }

        // A pending run reads the latest data when it starts, so a second one would add nothing.
        var waiting = await _db.ScheduleCalculationJobs
            .AsNoTracking()
            .Where(j => j.Status == CalculationStatus.Pending && regionIds.Contains(j.RegionId))
            .Select(j => j.RegionId)
            .ToListAsync(cancellationToken);

        var settings = await _db.GetSettingsAsync(cancellationToken);
        var slotLength = Duration.FromMinutes(settings.SlotLengthMinutes);

        var jobs = regionIds
            .Except(waiting)
            .Select(id => ScheduleCalculationJob.Create(id, slotLength))
            .ToList();

        if (jobs.Count == 0)
        {
            return 0;
        }

        _db.ScheduleCalculationJobs.AddRange(jobs);
        await _db.SaveChangesAsync(cancellationToken);

        foreach (var job in jobs)
        {
            await _queue.EnqueueAsync(job.Id, cancellationToken);
        }

        return jobs.Count;
    }
}
