using System.Net;
using System.Net.Sockets;

namespace PowerScheduler.Application.Features.Plugins;

/// <summary>
/// The HTTP access plugins get (<c>FactorContext.Http</c>): any public address, but never this machine or a
/// private network. The address is checked when the connection is made (after the name is resolved), so
/// redirects and tricks with DNS names cannot reach an internal address either.
/// </summary>
public static class PluginHttp
{
    public const string ClientName = "plugins";
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    public const long MaxResponseBytes = 1024 * 1024;

    /// <summary>
    /// The connection handler for the named client; it refuses non-public addresses.
    /// </summary>
    public static SocketsHttpHandler CreateHandler() => new()
    {
        UseProxy = false,
        AllowAutoRedirect = true,
        MaxAutomaticRedirections = 3,
        ConnectTimeout = TimeSpan.FromSeconds(5),
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        ConnectCallback = ConnectToPublicAddressAsync
    };

    /// <summary>
    /// True for addresses a plugin must not reach: this machine, private and link-local networks (which hold
    /// cloud metadata services), shared and multicast ranges.
    /// </summary>
    public static bool IsBlocked(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any)
            || address.Equals(IPAddress.Broadcast) || address.Equals(IPAddress.IPv6None))
        {
            return true;
        }

        var bytes = address.GetAddressBytes();
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return bytes[0] switch
            {
                0 or 10 or 127 => true,
                100 => bytes[1] is >= 64 and <= 127,
                169 => bytes[1] == 254,
                172 => bytes[1] is >= 16 and <= 31,
                192 => bytes[1] == 168 || (bytes[1] == 0 && bytes[2] == 0),
                198 => bytes[1] is 18 or 19,
                >= 224 => true,
                _ => false
            };
        }

        return address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast
               || address.IsIPv6UniqueLocal;
    }

    private static async ValueTask<Stream> ConnectToPublicAddressAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var host = context.DnsEndPoint.Host;
        var resolved = IPAddress.TryParse(host, out var literal)
            ? [literal]
            : await Dns.GetHostAddressesAsync(host, cancellationToken);

        var allowed = resolved.Where(address => !IsBlocked(address)).ToArray();
        if (allowed.Length == 0)
        {
            throw new HttpRequestException($"The address of '{host}' is not a public address, so plugins may not reach it.");
        }

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(allowed, context.DnsEndPoint.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
