using Mapster;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Factors.Dtos;
using PowerScheduler.Domain.Entities;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Factors.Services;

public sealed class FactorsService : IFactorsService
{
    private readonly AppDbContext _db;
    private readonly IEnumerable<IScheduleFactor> _registeredFactors;

    public FactorsService(AppDbContext db, IEnumerable<IScheduleFactor> registeredFactors)
    {
        _db = db;
        _registeredFactors = registeredFactors;
    }

    public async Task<PagedResult<FactorResponse>> GetListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var total = await _db.Factors.CountAsync(cancellationToken);
        var factors = await _db.Factors
            .AsNoTracking()
            .OrderBy(f => f.Key)
            .Skip(PagingRules.Skip(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<FactorResponse>
        {
            Items = factors.Select(f => f.Adapt<FactorResponse>()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<FactorResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var factor = await _db.Factors
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

        return factor?.Adapt<FactorResponse>();
    }

    public async Task<FactorResponse?> UpdateWeightAsync(
        Guid id,
        UpdateFactorWeightRequest request,
        CancellationToken cancellationToken)
    {
        var factor = await _db.Factors.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (factor is null)
        {
            return null;
        }

        factor.ChangeWeight(request.Weight);
        if (request.Enabled)
        {
            factor.Enable();
        }
        else
        {
            factor.Disable();
        }

        await _db.SaveChangesAsync(cancellationToken);
        return factor.Adapt<FactorResponse>();
    }

    public async Task<int> SyncRegisteredFactorsAsync(CancellationToken cancellationToken)
    {
        var registered = _registeredFactors.ToList();
        var duplicate = registered.GroupBy(f => f.Key).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"Factor key '{duplicate.Key}' is registered more than once.");
        }

        var existingKeys = await _db.Factors.Select(f => f.Key).ToListAsync(cancellationToken);
        var added = 0;

        foreach (var factor in registered.Where(f => !existingKeys.Contains(f.Key)))
        {
            _db.Factors.Add(Factor.Create(factor.Key, factor.DisplayName, factor.DefaultWeight));
            added++;
        }

        if (added > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return added;
    }
}
