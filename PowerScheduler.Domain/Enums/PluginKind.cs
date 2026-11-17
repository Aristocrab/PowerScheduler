namespace PowerScheduler.Domain.Enums;

/// <summary>
/// What a plugin written in the chat provides: one of these, or several together (at most one class of each).
/// </summary>
[Flags]
public enum PluginKind
{
    Factor = 1,
    Solver = 2,
    Widget = 4
}
