namespace PowerScheduler.Application.Features.Regions.Services;

public interface IDemoDataService
{
    /// <summary>
    /// Gives every region that has no consumer queues its demo sectors, queues and capacity
    /// (<see cref="DemoDataCatalog"/>). Regions that already have queues are not touched. Returns how many
    /// regions were filled.
    /// </summary>
    Task<int> EnsureDemoDataAsync(CancellationToken cancellationToken);
}
