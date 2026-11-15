using System.Threading.Channels;
using PowerScheduler.Application.Features.Calculations.Interfaces;

namespace PowerScheduler.Application.Features.Calculations;

public sealed class ChannelCalculationQueue : ICalculationQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>(
        new UnboundedChannelOptions { SingleReader = true });

    public ValueTask EnqueueAsync(Guid jobId, CancellationToken cancellationToken) =>
        _channel.Writer.WriteAsync(jobId, cancellationToken);

    public ValueTask<Guid> DequeueAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAsync(cancellationToken);
}
