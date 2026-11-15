namespace PowerScheduler.Application.Features.Plugins.Loading;

public static class PluginFileRules
{
    public const string Extension = ".dll";

    /// <summary>
    /// Accepts a plain file name ending in .dll. Anything that could point outside the plugins folder is rejected.
    /// </summary>
    public static bool TryNormalizeFileName(string? fileName, out string normalized, out string error)
    {
        normalized = string.Empty;
        error = string.Empty;

        var trimmed = fileName?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            error = "A file name is required.";
            return false;
        }

        if (trimmed != Path.GetFileName(trimmed) || trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            error = "The file name must not contain a path or invalid characters.";
            return false;
        }

        if (!trimmed.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) || trimmed.Length == Extension.Length)
        {
            error = "Only .dll files can be uploaded.";
            return false;
        }

        if (trimmed.Length > Domain.Entities.Plugin.FileNameMaxLength)
        {
            error = "The file name is too long.";
            return false;
        }

        normalized = trimmed;
        return true;
    }

    /// <summary>
    /// Copies the stream to a new file and stops as soon as it is larger than <paramref name="maxBytes"/>.
    /// Returns false for an empty or oversized stream.
    /// </summary>
    public static async Task<bool> TryCopyLimitedAsync(
        Stream source,
        string destinationPath,
        long maxBytes,
        CancellationToken cancellationToken)
    {
        await using var destination = new FileStream(
            destinationPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None);

        var buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            total += read;
            if (total > maxBytes)
            {
                return false;
            }

            await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        return total > 0;
    }
}
