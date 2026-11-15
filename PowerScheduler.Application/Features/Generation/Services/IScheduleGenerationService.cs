namespace PowerScheduler.Application.Features.Generation.Services;

public interface IScheduleGenerationService
{
    /// <summary>
    /// Asks the generator to (re)build the schedules of one region, or of every region that has a capacity
    /// when <paramref name="regionId"/> is null. Regions that already wait for a run are not queued twice.
    /// </summary>
    Task RequestAsync(Guid? regionId, CancellationToken cancellationToken);
}
