using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Algorithms.Dtos;
using PowerScheduler.Application.Features.Generation.Services;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.Application.Features.Settings;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Algorithms.Services;

public sealed class AlgorithmsService : IAlgorithmsService
{
    private readonly AppDbContext _db;
    private readonly IEnumerable<IScheduleSolver> _builtInSolvers;
    private readonly IPluginRegistry _pluginRegistry;
    private readonly IScheduleGenerationService _generation;

    public AlgorithmsService(
        AppDbContext db,
        IEnumerable<IScheduleSolver> solvers,
        IPluginRegistry pluginRegistry,
        IScheduleGenerationService generation)
    {
        _db = db;
        _builtInSolvers = solvers;
        _pluginRegistry = pluginRegistry;
        _generation = generation;
    }

    public async Task<PagedResult<AlgorithmResponse>> GetListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var all = await BuildAllAsync(cancellationToken);

        return new PagedResult<AlgorithmResponse>
        {
            Items = all.Skip(PagingRules.Skip(page, pageSize)).Take(pageSize).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = all.Count
        };
    }

    public async Task<AlgorithmResponse> SelectActiveAsync(
        SelectActiveAlgorithmRequest request,
        CancellationToken cancellationToken)
    {
        var all = await BuildAllAsync(cancellationToken);
        var selected = all.FirstOrDefault(a => a.Key == request.Key)
            ?? throw new DomainException("Algorithm does not exist.");

        if (!selected.Available)
        {
            throw new DomainException(
                "The plugin that provides this algorithm is switched off.",
                DomainErrorKind.Conflict);
        }

        var settings = await _db.GetSettingsAsync(cancellationToken);
        settings.SelectSolver(request.Key);
        await _db.SaveChangesAsync(cancellationToken);

        // A different algorithm builds different schedules, so rebuild at once.
        await _generation.RequestAutomaticAsync(null, cancellationToken);

        return (await BuildAllAsync(cancellationToken)).First(a => a.Key == request.Key);
    }

    private static LocalizedNameResponse ToResponse(LocalizedName name) => new() { Uk = name.Uk, En = name.En };

    private async Task<List<AlgorithmResponse>> BuildAllAsync(CancellationToken cancellationToken)
    {
        var plugins = await PluginReferences.BySolverKeyAsync(_db, cancellationToken);
        var settings = await _db.GetSettingsAsync(cancellationToken);

        return _builtInSolvers.Concat(_pluginRegistry.Solvers)
            .GroupBy(s => s.Key)
            .Select(g => g.First())
            .OrderBy(s => s.Key, StringComparer.Ordinal)
            .Select(s =>
            {
                var plugin = plugins.GetValueOrDefault(s.Key);
                return new AlgorithmResponse
                {
                    Key = s.Key,
                    Name = ToResponse(LocalizedNames.FromComponent(s.DisplayNames, $"Solver '{s.Key}'")),
                    Plugin = plugin,
                    Available = plugin?.Enabled ?? true,
                    IsActive = s.Key == settings.ActiveSolverKey
                };
            })
            .ToList();
    }
}
