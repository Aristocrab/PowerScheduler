using NodaTime;
using PowerScheduler.Application.Features.Overview.Services;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class OverviewSliceTests
{
    private static readonly Instant Now = Instant.FromUtc(2026, 3, 1, 12, 0);

    private static (Instant StartsAt, Instant EndsAt) Slot(int fromHours, int toHours) =>
        (Now + Duration.FromHours(fromHours), Now + Duration.FromHours(toHours));

    [Fact]
    public void Resolve_WithoutSlots_HasPower()
    {
        var status = QueueOutageStatus.Resolve([], Now);

        status.IsOutageNow.ShouldBeFalse();
        status.CurrentOutageEndsAt.ShouldBeNull();
        status.NextOutageStartsAt.ShouldBeNull();
    }

    [Fact]
    public void Resolve_FutureSlot_ReportsNextOutageOnly()
    {
        var status = QueueOutageStatus.Resolve([Slot(5, 7), Slot(2, 3)], Now);

        status.IsOutageNow.ShouldBeFalse();
        status.NextOutageStartsAt.ShouldBe(Now + Duration.FromHours(2));
    }

    [Fact]
    public void Resolve_PastSlotsAreIgnored()
    {
        var status = QueueOutageStatus.Resolve([Slot(-5, -3), Slot(-2, 0)], Now);

        status.IsOutageNow.ShouldBeFalse();
        status.NextOutageStartsAt.ShouldBeNull();
    }

    [Fact]
    public void Resolve_CurrentSlot_ReportsEndAndNext()
    {
        var status = QueueOutageStatus.Resolve([Slot(-1, 2), Slot(6, 8)], Now);

        status.IsOutageNow.ShouldBeTrue();
        status.CurrentOutageEndsAt.ShouldBe(Now + Duration.FromHours(2));
        status.NextOutageStartsAt.ShouldBe(Now + Duration.FromHours(6));
    }

    [Fact]
    public void Resolve_SlotStartingExactlyNow_IsCurrent()
    {
        QueueOutageStatus.Resolve([Slot(0, 1)], Now).IsOutageNow.ShouldBeTrue();
    }

    [Fact]
    public void Resolve_SlotEndingExactlyNow_IsNotCurrent()
    {
        QueueOutageStatus.Resolve([Slot(-2, 0)], Now).IsOutageNow.ShouldBeFalse();
    }

    [Fact]
    public void Resolve_BackToBackAndOverlappingSlots_FormOneOutage()
    {
        var status = QueueOutageStatus.Resolve([Slot(-1, 1), Slot(1, 3), Slot(2, 4), Slot(9, 10)], Now);

        status.IsOutageNow.ShouldBeTrue();
        status.CurrentOutageEndsAt.ShouldBe(Now + Duration.FromHours(4));
        status.NextOutageStartsAt.ShouldBe(Now + Duration.FromHours(9));
    }

    [Fact]
    public void Resolve_EpochSlotIsHandled()
    {
        var epochNow = Instant.FromUtc(1970, 1, 1, 0, 30);
        var slot = (Instant.FromUtc(1970, 1, 1, 0, 0), Instant.FromUtc(1970, 1, 1, 1, 0));

        QueueOutageStatus.Resolve([slot], epochNow).IsOutageNow.ShouldBeTrue();
    }
}
