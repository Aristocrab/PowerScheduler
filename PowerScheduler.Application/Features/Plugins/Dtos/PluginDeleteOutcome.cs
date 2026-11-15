namespace PowerScheduler.Application.Features.Plugins.Dtos;

public enum PluginDeleteOutcome
{
    Deleted = 0,
    NotFound = 1,
    BuiltIn = 2,
    ActiveAlgorithm = 3,
    FileInUse = 4
}
