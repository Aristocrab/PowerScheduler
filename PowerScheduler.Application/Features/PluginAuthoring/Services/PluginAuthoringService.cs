using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using PowerScheduler.Application.Features.PluginAuthoring.Dtos;
using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.PluginAuthoring.Services;

public sealed class PluginAuthoringService : IPluginAuthoringService
{
    public const string FileNamePrefix = "ai-";

    private readonly IPluginUploadService _upload;
    private readonly IPluginRegistry _registry;
    private readonly ILogger<PluginAuthoringService> _logger;

    public PluginAuthoringService(IPluginUploadService upload, IPluginRegistry registry, ILogger<PluginAuthoringService> logger)
    {
        _upload = upload;
        _registry = registry;
        _logger = logger;
    }

    public Task<AuthorPluginResult> CheckAsync(AuthorPluginRequest request, CancellationToken cancellationToken)
    {
        var problem = CheckRequest(request);
        if (problem is not null)
        {
            return Task.FromResult(Failed(problem));
        }

        var compiled = PluginCompiler.Compile(request.Code, request.NameUk, request.NameEn);
        return Task.FromResult(compiled.Succeeded ? new AuthorPluginResult { Succeeded = true } : Failed(compiled.Errors));
    }

    public async Task<AuthorPluginResult> CreateAsync(AuthorPluginRequest request, CancellationToken cancellationToken)
    {
        var problem = CheckRequest(request);
        if (problem is not null)
        {
            return Failed(problem);
        }

        var compiled = PluginCompiler.Compile(request.Code, request.NameUk, request.NameEn);
        if (!compiled.Succeeded || compiled.Assembly is null)
        {
            return Failed(compiled.Errors);
        }

        var test = await PluginSmokeTest.RunAsync(compiled.Assembly, request.Kind, cancellationToken);
        if (!test.Succeeded || test.Key is null)
        {
            return Failed(test.Errors);
        }

        foreach (var (componentKind, key) in test.Keys)
        {
            var taken = componentKind switch
            {
                PluginKind.Factor => _registry.IsFactorKeyTaken(key),
                PluginKind.Solver => _registry.IsSolverKeyTaken(key),
                _ => _registry.IsWidgetKeyTaken(key)
            };
            if (taken)
            {
                return Failed($"The key '{key}' is already used by another {componentKind.ToString().ToLowerInvariant()}. Choose a different key.");
            }
        }

        await using var content = new MemoryStream(compiled.Assembly);
        var uploaded = await _upload.UploadAsync(
            new UploadPluginRequest { FileName = $"{FileNamePrefix}{test.Key}.dll", Content = content, Enabled = false },
            cancellationToken);
        if (uploaded.Outcome != UploadPluginOutcome.Uploaded)
        {
            return Failed(uploaded.Error ?? "The plugin could not be stored.");
        }

        _logger.LogInformation(
            "Plugin {Key} written in the chat was created (switched off); source SHA-256 {CodeHash}",
            test.Key,
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.Code))));
        return new AuthorPluginResult { Succeeded = true, Plugin = uploaded.Plugin };
    }

    private static string? CheckRequest(AuthorPluginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NameUk) || string.IsNullOrWhiteSpace(request.NameEn))
        {
            return "Both names (Ukrainian and English) are required.";
        }

        if (request.NameUk.Length > AuthorPluginRequest.NameMaxLength || request.NameEn.Length > AuthorPluginRequest.NameMaxLength)
        {
            return $"A name may have at most {AuthorPluginRequest.NameMaxLength} characters.";
        }

        return PluginCompiler.CheckLimits(request.Code);
    }

    private static AuthorPluginResult Failed(string error) => new() { Succeeded = false, Errors = [error] };

    private static AuthorPluginResult Failed(IReadOnlyList<string> errors) => new() { Succeeded = false, Errors = errors };
}
