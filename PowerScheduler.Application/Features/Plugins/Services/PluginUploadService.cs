using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Factors.Services;
using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Plugins.Services;

public sealed class PluginUploadService : IPluginUploadService
{
    private readonly AppDbContext _db;
    private readonly IOptions<PluginOptions> _options;
    private readonly IPluginRegistry _registry;
    private readonly IFactorsService _factors;
    private readonly ILogger<PluginUploadService> _logger;

    public PluginUploadService(
        AppDbContext db,
        IOptions<PluginOptions> options,
        IPluginRegistry registry,
        IFactorsService factors,
        ILogger<PluginUploadService> logger)
    {
        _db = db;
        _options = options;
        _registry = registry;
        _factors = factors;
        _logger = logger;
    }

    /// <summary>
    /// Stores an uploaded plugin DLL in the plugins folder after checking it really provides factors or solvers.
    /// The plugin is loaded at once, so it needs no restart.
    /// </summary>
    public async Task<UploadPluginResult> UploadAsync(UploadPluginRequest request, CancellationToken cancellationToken)
    {
        if (!PluginFileRules.TryNormalizeFileName(request.FileName, out var fileName, out var nameError))
        {
            return Invalid(nameError);
        }

        var folder = _options.Value.Folder;
        Directory.CreateDirectory(folder);

        var finalPath = Path.Combine(folder, fileName);
        if (File.Exists(finalPath))
        {
            return AlreadyExists(fileName);
        }

        var stagingPath = Path.Combine(folder, $".upload-{Guid.NewGuid():N}.tmp");
        try
        {
            var maxBytes = _options.Value.MaxUploadBytes;
            if (!await PluginFileRules.TryCopyLimitedAsync(request.Content, stagingPath, maxBytes, cancellationToken))
            {
                return Invalid($"The file is empty or larger than {maxBytes} bytes.");
            }

            var inspected = PluginLoader.Inspect(stagingPath);
            if (inspected.Error is not null)
            {
                return Invalid($"The plugin was rejected: {inspected.Error}");
            }

            var factorKeys = inspected.Factors.Select(f => f.Key).ToList();
            var solverKeys = inspected.Solvers.Select(s => s.Key).ToList();
            if (factorKeys.Count == 0 && solverKeys.Count == 0 && inspected.Widgets.Count == 0)
            {
                return Invalid("The assembly does not contain any factor, solver or dashboard widget.");
            }

            foreach (var warning in inspected.Warnings)
            {
                _logger.LogWarning("Uploaded plugin {FileName}: {Warning}", fileName, warning);
            }

            try
            {
                File.Move(stagingPath, finalPath, overwrite: false);
            }
            catch (IOException) when (File.Exists(finalPath))
            {
                return AlreadyExists(fileName);
            }

            var loaded = _registry.Register(PluginLoader.LoadFile(finalPath));
            _logger.LogInformation(
                "Plugin {FileName} registered: {Factors} factor(s), {Solvers} algorithm(s), widgets [{Widgets}]",
                fileName,
                loaded.Factors.Count,
                loaded.Solvers.Count,
                string.Join(", ", loaded.Widgets.Select(widget => $"{widget.Key} ({widget.Size})")));
            var loadedFactorKeys = loaded.Factors.Select(f => f.Key).ToList();
            var loadedSolverKeys = loaded.Solvers.Select(s => s.Key).ToList();

            var plugin = await _db.Plugins.FirstOrDefaultAsync(
                p => p.FileName.ToLower() == fileName.ToLower(),
                cancellationToken);

            if (plugin is null)
            {
                plugin = Plugin.Create(fileName, inspected.Name, inspected.Version, loadedFactorKeys, loadedSolverKeys, request.Enabled);
                _db.Plugins.Add(plugin);
            }
            else
            {
                plugin.Refresh(inspected.Name, inspected.Version, loadedFactorKeys, loadedSolverKeys);
            }

            if (loaded.Error is not null)
            {
                plugin.MarkFailed(loaded.Error);
            }

            await _db.SaveChangesAsync(cancellationToken);
            await _factors.SyncRegisteredFactorsAsync(cancellationToken);

            _logger.LogInformation("Plugin {FileName} uploaded and loaded", fileName);
            return new UploadPluginResult
            {
                Outcome = UploadPluginOutcome.Uploaded,
                Plugin = plugin.Adapt<PluginResponse>()
            };
        }
        finally
        {
            if (File.Exists(stagingPath))
            {
                File.Delete(stagingPath);
            }
        }
    }

    private static UploadPluginResult Invalid(string error) =>
        new() { Outcome = UploadPluginOutcome.InvalidFile, Error = error };

    private static UploadPluginResult AlreadyExists(string fileName) =>
        new()
        {
            Outcome = UploadPluginOutcome.AlreadyExists,
            Error = $"A plugin file named '{fileName}' already exists."
        };
}
