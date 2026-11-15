using NodaTime;
using PowerScheduler.Application.Features.Calculations;
using PowerScheduler.Application.Features.Factors.BuiltIn;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class HolidaysFactorTests
{
    [Theory]
    [InlineData(2024, 5, 5)]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 12)]
    [InlineData(2027, 5, 2)]
    public void OrthodoxEaster_IsComputedForAnyYear(int year, int month, int day)
    {
        UkrainianHolidays.OrthodoxEaster(year).ShouldBe(new LocalDate(year, month, day));
    }

    [Theory]
    [InlineData(2026, 1, 1)]
    [InlineData(2026, 3, 8)]
    [InlineData(2026, 6, 28)]
    [InlineData(2026, 8, 24)]
    [InlineData(2026, 10, 1)]
    [InlineData(2026, 12, 25)]
    [InlineData(2026, 4, 12)]
    [InlineData(2026, 5, 31)]
    [InlineData(2025, 4, 20)]
    [InlineData(2025, 6, 8)]
    public void IsHoliday_RecognisesFixedAndMovableNationalHolidays(int year, int month, int day)
    {
        UkrainianHolidays.IsHoliday(new LocalDate(year, month, day)).ShouldBeTrue();
    }

    [Theory]
    [InlineData(2026, 1, 7)]
    [InlineData(2026, 5, 1)]
    [InlineData(2026, 5, 9)]
    [InlineData(2026, 3, 9)]
    [InlineData(2026, 4, 13)]
    public void IsHoliday_IsFalseForOrdinaryDays(int year, int month, int day)
    {
        UkrainianHolidays.IsHoliday(new LocalDate(year, month, day)).ShouldBeFalse();
    }

    [Fact]
    public async Task Factor_ScoresHolidaySlotsAsFullyTolerantAndOthersAsZero()
    {
        var zone = DateTimeZoneProviders.Tzdb["Europe/Kyiv"];
        var start = new LocalDate(2026, 8, 23).AtStartOfDayInZone(zone).ToInstant();
        var end = new LocalDate(2026, 8, 26).AtStartOfDayInZone(zone).ToInstant();
        var slots = CalculationSlotGrid.Build(start, end, Duration.FromHours(12));
        var context = new FactorContext
        {
            RegionId = Guid.NewGuid(),
            RegionCode = "ua-32",
            TimeZone = zone,
            Period = new Interval(start, end),
            Slots = slots
        };

        var result = await new PublicHolidaysFactor().EvaluateAsync(context, CancellationToken.None);

        // 23rd: no, 24th (Independence Day): yes for both halves, 25th: no.
        result.Scores.Select(s => s.Tolerance).ShouldBe([0.0, 0.0, 1.0, 1.0, 0.0, 0.0]);
        new PublicHolidaysFactor().Key.ShouldBe("public-holidays");
    }
}
