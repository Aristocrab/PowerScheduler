using PowerScheduler.Application.Features.Calculations.Interfaces;
using PowerScheduler.Application.Features.Calculations.Services;

namespace PowerScheduler.WebApi.Infrastructure;

public sealed class CalculationWorker : BackgroundService
{
    private readonly ICalculationQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CalculationWorker> _logger;

    public CalculationWorker(
        ICalculationQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<CalculationWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await RecoverAsync(stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                var jobId = await _queue.DequeueAsync(stoppingToken);
                await RunJobAsync(jobId, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutting down.
        }
    }

    private async Task RecoverAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var execution = scope.ServiceProvider.GetRequiredService<ICalculationExecutionService>();

            var pending = await execution.RecoverAsync(cancellationToken);
            foreach (var jobId in pending)
            {
                await _queue.EnqueueAsync(jobId, cancellationToken);
            }

            if (pending.Count > 0)
            {
                _logger.LogInformation("Re-queued {Count} pending calculation(s)", pending.Count);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Recovering calculation jobs failed");
        }
    }

    private async Task RunJobAsync(Guid jobId, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var execution = scope.ServiceProvider.GetRequiredService<ICalculationExecutionService>();
            await execution.ExecuteAsync(jobId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Calculation {JobId} crashed the worker iteration", jobId);
        }
    }
}
