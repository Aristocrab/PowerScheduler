namespace PowerScheduler.Application.Features.Calculations.Interfaces;

public interface ICalculationQueue
{
    ValueTask EnqueueAsync(Guid jobId, CancellationToken cancellationToken);

    ValueTask<Guid> DequeueAsync(CancellationToken cancellationToken);
}
