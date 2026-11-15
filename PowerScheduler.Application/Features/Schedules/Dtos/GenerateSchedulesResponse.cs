namespace PowerScheduler.Application.Features.Schedules.Dtos;

public sealed class GenerateSchedulesResponse
{
    /// <summary>
    /// How many regions were queued for generation; 0 when no region has a capacity or all are already waiting.
    /// </summary>
    public required int QueuedRuns { get; init; }
}
