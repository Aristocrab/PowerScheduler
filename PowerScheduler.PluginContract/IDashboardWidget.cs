using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NodaTime;

namespace PowerScheduler.PluginContract;

/// <summary>
/// A block a plugin adds to the dashboard. The plugin only describes what to show (<see cref="WidgetContent"/>);
/// the site draws it, so a widget always looks like the rest of the page.
/// </summary>
public interface IDashboardWidget
{
    /// <summary>Lowercase kebab-case, unique among all widgets.</summary>
    string Key { get; }

    /// <summary>The title in every language of <see cref="PluginLanguages"/>.</summary>
    IReadOnlyDictionary<string, string> DisplayNames { get; }

    /// <summary>
    /// How the widget is laid out: half or the full width of the dashboard, or <see cref="WidgetSize.Small"/>, a compact card
    /// in the row of key figures. On a phone every widget takes the full width.
    /// </summary>
    WidgetSize Size => WidgetSize.Half;

    /// <summary>
    /// Builds what to show right now. The result is cached for a minute and the call is cut off after five seconds;
    /// a widget that throws or is too slow is shown as unavailable and does not affect the others.
    /// </summary>
    Task<WidgetContent> BuildAsync(WidgetContext context, CancellationToken cancellationToken);
}

public enum WidgetSize
{
    Half,
    Full,

    /// <summary>
    /// A compact card that sits in the row of key figures, like "queues without power". It is meant for
    /// <see cref="StatWidgetContent"/>: the label is shown small, the value large and the hint under it.
    /// </summary>
    Small
}

public sealed class WidgetContext
{
    /// <summary>The interface language of the person looking at the dashboard: "uk" or "en". Texts in the result should use it.</summary>
    public required string Language { get; init; }

    public required Instant Now { get; init; }

    /// <summary>A read-only snapshot of every region and its outages right now.</summary>
    public required IReadOnlyList<RegionSnapshot> Regions { get; init; }

    public PluginSettings Settings { get; init; } = PluginSettings.Empty;

    /// <summary>What the widget writes goes to the server log under the category <c>Plugin.&lt;key&gt;</c>.</summary>
    public ILogger Logger { get; init; } = NullLogger.Instance;

    /// <summary>The same guarded HTTP client as in <see cref="FactorContext.Http"/>.</summary>
    public HttpClient Http { get; init; } = DisabledHttp.Client;
}

public sealed class RegionSnapshot
{
    public required string Code { get; init; }

    /// <summary>The region name in Ukrainian.</summary>
    public required string Name { get; init; }

    /// <summary>The region name in English; the Ukrainian one when there is no translation.</summary>
    public string? NameEnglish { get; init; }

    public required int QueueCount { get; init; }

    public required int QueuesWithoutPowerNow { get; init; }

    /// <summary>The load, in MW, of the queues that are without power now.</summary>
    public required decimal OutageLoadMw { get; init; }

    public required IReadOnlyList<QueueSnapshot> Queues { get; init; }
}

public sealed class QueueSnapshot
{
    public required int Number { get; init; }

    public required string Name { get; init; }

    public required decimal LoadMw { get; init; }

    public required bool IsOutageNow { get; init; }

    public Instant? CurrentOutageEndsAt { get; init; }

    public Instant? NextOutageStartsAt { get; init; }
}
