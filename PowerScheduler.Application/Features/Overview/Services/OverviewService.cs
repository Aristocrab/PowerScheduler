using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using NodaTime;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Overview.Dtos;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Enums;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Overview.Services;

public sealed class OverviewService : IOverviewService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly IEnumerable<IScheduleSolver> _builtInSolvers;
    private readonly IPluginRegistry _pluginRegistry;

    public OverviewService(AppDbContext db, IClock clock, IEnumerable<IScheduleSolver> solvers, IPluginRegistry pluginRegistry)
    {
        _db = db;
        _clock = clock;
        _builtInSolvers = solvers;
        _pluginRegistry = pluginRegistry;
    }

    public async Task<OverviewResponse> GetOverviewAsync(CancellationToken cancellationToken)
    {
        var now = _clock.GetCurrentInstant();

        var queuesOffNow = await (
                from slot in _db.ScheduleSlots
                join schedule in _db.Schedules on slot.ScheduleId equals schedule.Id
                where schedule.Status == ScheduleStatus.Published
                      && slot.StartsAt <= now
                      && now < slot.EndsAt
                select slot.QueueId)
            .Distinct()
            .CountAsync(cancellationToken);

        return new OverviewResponse
        {
            GeneratedAt = now,
            RegionCount = await _db.Regions.CountAsync(cancellationToken),
            GridSectorCount = await _db.GridSectors.CountAsync(cancellationToken),
            ConsumerQueueCount = await _db.ConsumerQueues.CountAsync(cancellationToken),
            PublishedScheduleCount = await _db.Schedules.CountAsync(
                s => s.Status == ScheduleStatus.Published,
                cancellationToken),
            QueuesWithoutPowerNow = queuesOffNow,
            EnabledFactorCount = await _db.Factors.CountAsync(f => f.Weight.Enabled, cancellationToken),
            AvailableSolverCount = _builtInSolvers.Concat(_pluginRegistry.Solvers).Select(s => s.Key).Distinct().Count()
        };
    }

    public async Task<PagedResult<RegionMapResponse>> GetMapAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var total = await _db.Regions.CountAsync(cancellationToken);
        var regions = await RegionsWithTopology()
            .OrderBy(r => r.Name)
            .ThenBy(r => r.Id)
            .Skip(PagingRules.Skip(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<RegionMapResponse>
        {
            Items = await BuildAsync(regions, cancellationToken),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<RegionMapResponse?> GetRegionMapAsync(Guid regionId, CancellationToken cancellationToken)
    {
        var region = await RegionsWithTopology().FirstOrDefaultAsync(r => r.Id == regionId, cancellationToken);
        if (region is null)
        {
            return null;
        }

        return (await BuildAsync([region], cancellationToken)).Single();
    }

    private IQueryable<Region> RegionsWithTopology() =>
        _db.Regions
            .AsNoTracking()
            .AsSplitQuery()
            .Include(r => r.GridSectors)
            .Include(r => r.ConsumerQueues);

    private async Task<List<RegionMapResponse>> BuildAsync(
        IReadOnlyList<Region> regions,
        CancellationToken cancellationToken)
    {
        var now = _clock.GetCurrentInstant();
        var regionIds = regions.Select(r => r.Id).ToList();

        var upcoming = await (
                from slot in _db.ScheduleSlots.AsNoTracking()
                join schedule in _db.Schedules.AsNoTracking() on slot.ScheduleId equals schedule.Id
                where schedule.Status == ScheduleStatus.Published
                      && regionIds.Contains(schedule.RegionId)
                      && slot.EndsAt > now
                select new { slot.QueueId, slot.StartsAt, slot.EndsAt })
            .ToListAsync(cancellationToken);

        var slotsByQueue = upcoming
            .GroupBy(s => s.QueueId)
            .ToDictionary(g => g.Key, g => g.Select(s => (s.StartsAt, s.EndsAt)).ToList());

        return regions.Select(region => BuildRegion(region, slotsByQueue, now)).ToList();
    }

    private static RegionMapResponse BuildRegion(
        Region region,
        IReadOnlyDictionary<Guid, List<(Instant StartsAt, Instant EndsAt)>> slotsByQueue,
        Instant now)
    {
        var sectors = region.GridSectors
            .OrderBy(s => s.Name, StringComparer.Ordinal)
            .Select(sector =>
            {
                var queues = region.ConsumerQueues
                    .Where(q => q.GridSectorId == sector.Id)
                    .OrderBy(q => q.Number)
                    .Select(queue =>
                    {
                        var status = QueueOutageStatus.Resolve(
                            slotsByQueue.TryGetValue(queue.Id, out var slots) ? slots : [],
                            now);

                        return new QueueStatusResponse
                        {
                            QueueId = queue.Id,
                            Number = queue.Number,
                            Name = queue.Name,
                            Priority = queue.Priority,
                            LoadMw = queue.LoadMw,
                            IsOutageNow = status.IsOutageNow,
                            CurrentOutageEndsAt = status.CurrentOutageEndsAt,
                            NextOutageStartsAt = status.NextOutageStartsAt
                        };
                    })
                    .ToList();

                return new SectorMapResponse
                {
                    Id = sector.Id,
                    Name = sector.Name,
                    CapacityMw = sector.CapacityMw,
                    OutageLoadMw = queues.Where(q => q.IsOutageNow).Sum(q => q.LoadMw),
                    Queues = queues
                };
            })
            .ToList();

        return new RegionMapResponse
        {
            RegionId = region.Id,
            Name = region.Name,
            Code = region.Code,
            GeneratedAt = now,
            QueuesWithoutPowerNow = sectors.Sum(s => s.Queues.Count(q => q.IsOutageNow)),
            Sectors = sectors
        };
    }
}
