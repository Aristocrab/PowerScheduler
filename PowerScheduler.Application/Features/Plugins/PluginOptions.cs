namespace PowerScheduler.Application.Features.Plugins;

public sealed class PluginOptions
{
    public const string SectionName = "Plugins";

    public const long DefaultMaxUploadBytes = 20L * 1024 * 1024;

    /// <summary>
    /// Absolute path of the folder scanned for plugin DLLs. Set by the host from <c>Plugins:Folder</c>.
    /// </summary>
    public string Folder { get; set; } = string.Empty;

    public long MaxUploadBytes { get; set; } = DefaultMaxUploadBytes;
}
