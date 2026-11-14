using Mapster;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.ConsumerQueues.Dtos;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Application.Features.ConsumerQueues.Services;

public sealed class ConsumerQueuesService : IConsumerQueuesService
{
    private readonly AppDbContext _db;

    public ConsumerQueuesService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<ConsumerQueueResponse>> GetListAsync(
        Guid? regionId,
        Guid? gridSectorId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var query = _db.ConsumerQueues.AsNoTracking();
        if (regionId is not null)
        {
            query = query.Where(q => q.RegionId == regionId);
        }

        if (gridSectorId is not null)
        {
            query = query.Where(q => q.GridSectorId == gridSectorId);
        }

        var total = await query.CountAsync(cancellationToken);
        var queues = await query
            .OrderBy(q => q.GridSectorId)
            .ThenBy(q => q.Number)
            .Skip(PagingRules.Skip(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ConsumerQueueResponse>
        {
            Items = queues.Select(q => q.Adapt<ConsumerQueueResponse>()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<ConsumerQueueResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var queue = await _db.ConsumerQueues
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);

        return queue?.Adapt<ConsumerQueueResponse>();
    }

    public async Task<ConsumerQueueResponse> CreateAsync(
        CreateConsumerQueueRequest request,
        CancellationToken cancellationToken)
    {
        var region = await _db.Regions
            .Include(r => r.GridSectors)
            .Include(r => r.ConsumerQueues)
            .FirstOrDefaultAsync(
                r => r.GridSectors.Any(s => s.Id == request.GridSectorId),
                cancellationToken)
            ?? throw new DomainException("Grid sector not found.");

        var queue = region.AddConsumerQueue(
            request.GridSectorId,
            request.Number,
            request.Name,
            request.Priority,
            request.LoadMw);
        await _db.SaveChangesAsync(cancellationToken);

        return queue.Adapt<ConsumerQueueResponse>();
    }

    public async Task<ConsumerQueueResponse?> UpdateAsync(
        Guid id,
        UpdateConsumerQueueRequest request,
        CancellationToken cancellationToken)
    {
        var region = await FindRegionByQueueAsync(id, cancellationToken);
        if (region is null)
        {
            return null;
        }

        region.UpdateConsumerQueue(id, request.Name, request.Priority, request.LoadMw);
        await _db.SaveChangesAsync(cancellationToken);

        return region.ConsumerQueues.First(q => q.Id == id).Adapt<ConsumerQueueResponse>();
    }

    public async Task<DeleteResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var region = await FindRegionByQueueAsync(id, cancellationToken);
        if (region is null)
        {
            return DeleteResult.NotFound;
        }

        if (await _db.ScheduleSlots.AnyAsync(s => s.QueueId == id, cancellationToken)
            || await _db.ScheduleConstraints.AnyAsync(c => c.QueueId == id, cancellationToken))
        {
            return DeleteResult.HasDependents;
        }

        region.RemoveConsumerQueue(id);
        await _db.SaveChangesAsync(cancellationToken);
        return DeleteResult.Deleted;
    }

    private Task<Region?> FindRegionByQueueAsync(Guid queueId, CancellationToken cancellationToken) =>
        _db.Regions
            .Include(r => r.ConsumerQueues)
            .FirstOrDefaultAsync(r => r.ConsumerQueues.Any(q => q.Id == queueId), cancellationToken);
}
