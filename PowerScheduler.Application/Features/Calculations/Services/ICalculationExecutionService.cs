namespace PowerScheduler.Application.Features.Calculations.Services;

public interface ICalculationExecutionService
{
    /// <summary>
    /// Fails jobs that were interrupted by a restart and returns the ids of jobs still waiting to run.
    /// </summary>
    Task<IReadOnlyList<Guid>> RecoverAsync(CancellationToken cancellationToken);

    Task ExecuteAsync(Guid jobId, CancellationToken cancellationToken);
}
