using PowerScheduler.PluginContract;

// The application assembly also carries the built-in factors and algorithms, so it declares a plugin name too.
[assembly: PluginDisplayName("PowerScheduler (вбудовані)", "PowerScheduler (built-in)")]

namespace PowerScheduler.Application;

public sealed class ApplicationAssemblyMarker
{
}
