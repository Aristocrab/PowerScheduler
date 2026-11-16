using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NodaTime;

namespace PowerScheduler.PluginContract;

public sealed class FactorContext
{
    public required Guid RegionId { get; init; }

    public required string RegionCode { get; init; }

    public required DateTimeZone TimeZone { get; init; }

    public required Interval Period { get; init; }

    public required IReadOnlyList<SlotDescriptor> Slots { get; init; }

    /// <summary>
    /// A logger for this factor; what it writes goes to the server log under the category <c>Plugin.&lt;key&gt;</c>.
    /// Never null: a context built without one logs nowhere.
    /// </summary>
    public ILogger Logger { get; init; } = NullLogger.Instance;

    /// <summary>
    /// The only way a factor should make HTTP requests (for example to fetch a forecast). Requests to this
    /// machine and to private networks (loopback, 10.x, 192.168.x, 169.254.x and the like) are refused, each
    /// request is limited to 10 seconds and a response to 1 MB. Never null: a context built without one
    /// refuses every request.
    /// </summary>
    public HttpClient Http { get; init; } = DisabledHttp.Client;

    /// <summary>
    /// The settings an administrator set for the plugin this factor belongs to; empty when the plugin declares none.
    /// </summary>
    public PluginSettings Settings { get; init; } = PluginSettings.Empty;
}

internal static class DisabledHttp
{
    public static readonly HttpClient Client = new(new RefusingHandler());

    private sealed class RefusingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("HTTP requests are not available in this context.");
    }
}
