using NodaTime;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using Shouldly;

namespace PowerScheduler.Tests.Domain;

public sealed class FactorTests
{
    [Fact]
    public void Create_SetsDefaultWeightAndEnables()
    {
        var factor = Factor.Create("night-hours", " Night hours ", 0.8);

        factor.Key.ShouldBe("night-hours");
        factor.DisplayName.ShouldBe("Night hours");
        factor.Weight.Value.ShouldBe(0.8);
        factor.Weight.Enabled.ShouldBeTrue();
        factor.Weight.FactorId.ShouldBe(factor.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Weather")]
    [InlineData("night_hours")]
    [InlineData("-weather")]
    public void Create_WithInvalidKey_Throws(string key)
    {
        Should.Throw<DomainException>(() => Factor.Create(key, "Name", 0.5));
    }

    [Fact]
    public void Create_WithBlankName_Throws()
    {
        Should.Throw<DomainException>(() => Factor.Create("weather", " ", 0.5));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(1.01)]
    [InlineData(double.NaN)]
    public void Create_WithWeightOutOfRange_Throws(double weight)
    {
        Should.Throw<DomainException>(() => Factor.Create("weather", "Weather", weight));
    }

    [Fact]
    public void ChangeWeight_UpdatesValue_AndRejectsInvalid()
    {
        var factor = Factor.Create("weather", "Weather", 0.5);

        factor.ChangeWeight(0.9);
        factor.Weight.Value.ShouldBe(0.9);

        Should.Throw<DomainException>(() => factor.ChangeWeight(2));
        factor.Weight.Value.ShouldBe(0.9);
    }

    [Fact]
    public void DisableAndEnable_TogglesFlag()
    {
        var factor = Factor.Create("weather", "Weather", 0.5);

        factor.Disable();
        factor.Weight.Enabled.ShouldBeFalse();

        factor.Enable();
        factor.Weight.Enabled.ShouldBeTrue();
    }

    [Fact]
    public void PublicHoliday_Create_ValidatesName()
    {
        var date = new LocalDate(2026, 8, 24);

        var holiday = PublicHoliday.Create(date, " Independence Day ", null);

        holiday.Name.ShouldBe("Independence Day");
        holiday.Date.ShouldBe(date);
        holiday.RegionId.ShouldBeNull();
        Should.Throw<DomainException>(() => PublicHoliday.Create(date, " ", null));
        Should.Throw<DomainException>(() => PublicHoliday.Create(date, "Name", Guid.Empty));
    }

    [Fact]
    public void PublicHoliday_Update_ChangesValues()
    {
        var holiday = PublicHoliday.Create(new LocalDate(2026, 1, 1), "New Year", null);
        var regionId = Guid.NewGuid();

        holiday.Update(new LocalDate(2026, 1, 7), "Christmas", regionId);

        holiday.Date.ShouldBe(new LocalDate(2026, 1, 7));
        holiday.Name.ShouldBe("Christmas");
        holiday.RegionId.ShouldBe(regionId);
    }
}
