using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins;

/// <summary>
/// Turns the names a plugin component declares into a <see cref="LocalizedName"/>; a missing or blank
/// translation is an error that names the offender.
/// </summary>
public static class LocalizedNames
{
    public static LocalizedName FromComponent(IReadOnlyDictionary<string, string>? names, string owner)
    {
        if (names is null)
        {
            throw new InvalidOperationException($"{owner} does not declare its names.");
        }

        foreach (var language in PluginLanguages.All)
        {
            if (!names.TryGetValue(language, out var value) || string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"{owner} has no '{language}' name.");
            }
        }

        return LocalizedName.Create(names[PluginLanguages.Ukrainian], names[PluginLanguages.English]);
    }

    public static LocalizedName FromAttribute(PluginDisplayNameAttribute? attribute)
    {
        if (attribute is null)
        {
            throw new InvalidOperationException(
                "The assembly has no [assembly: PluginDisplayName(\"uk\", \"en\")] attribute.");
        }

        if (string.IsNullOrWhiteSpace(attribute.Ukrainian))
        {
            throw new InvalidOperationException("The plugin has no 'uk' name.");
        }

        if (string.IsNullOrWhiteSpace(attribute.English))
        {
            throw new InvalidOperationException("The plugin has no 'en' name.");
        }

        return LocalizedName.Create(attribute.Ukrainian, attribute.English);
    }
}
