using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Plugins.Services;

public sealed class PluginUploadService : IPluginUploadService
{
    private readonly AppDbContext _db;
    private readonly IOptions<PluginOptions> _options;
    private readonly ILogger<PluginUploadService> _logger;

    public PluginUploadService(AppDbContext db, IOptions<PluginOptions> options, ILogger<PluginUploadService> logger)
    {
        _db = db;
        _options = options;
        _logger = logger;
    }

    /// <summary>
    /// Stores an uploaded plugin DLL in the plugins folder after checking it really provides factors or solvers.
    /// Plugins are registered once at startup, so the stored plugin becomes active after the next restart.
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
                return Invalid($"The file is not a loadable .NET assembly: {inspected.Error}");
            }

            var factorKeys = inspected.Factors.Select(f => f.Key).ToList();
            var solverKeys = inspected.Solvers.Select(s => s.Key).ToList();
            if (factorKeys.Count == 0 && solverKeys.Count == 0)
            {
                return Invalid("The assembly does not contain any factor or solver.");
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

            var plugin = await _db.Plugins.FirstOrDefaultAsync(
                p => p.FileName.ToLower() == fileName.ToLower(),
                cancellationToken);

            if (plugin is null)
            {
                plugin = Plugin.Create(fileName, inspected.Name, inspected.Version, factorKeys, solverKeys);
                _db.Plugins.Add(plugin);
            }
            else
            {
                plugin.Refresh(inspected.Name, inspected.Version, factorKeys, solverKeys);
            }

            plugin.MarkAwaitingRestart();
            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Plugin {FileName} uploaded; it becomes active after a restart", fileName);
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
