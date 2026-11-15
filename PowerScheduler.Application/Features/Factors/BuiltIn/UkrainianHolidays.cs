using NodaTime;

namespace PowerScheduler.Application.Features.Factors.BuiltIn;

/// <summary>
/// Ukrainian national public holidays, hardcoded: fixed dates plus the ones that follow Orthodox Easter,
/// which are computed for any year.
/// </summary>
public static class UkrainianHolidays
{
    private static readonly (int Month, int Day)[] FixedDates =
    [
        (1, 1), // New Year
        (3, 8), // International Women's Day
        (6, 28), // Constitution Day
        (8, 24), // Independence Day
        (10, 1), // Defenders Day
        (12, 25) // Christmas
    ];

    public static bool IsHoliday(LocalDate date)
    {
        if (FixedDates.Any(d => d.Month == date.Month && d.Day == date.Day))
        {
            return true;
        }

        var easter = OrthodoxEaster(date.Year);
        return date == easter || date == easter.PlusDays(49);
    }

    /// <summary>
    /// Orthodox Easter Sunday in the Gregorian calendar (Meeus' Julian algorithm, converted).
    /// </summary>
    public static LocalDate OrthodoxEaster(int year)
    {
        var a = year % 4;
        var b = year % 7;
        var c = year % 19;
        var d = ((19 * c) + 15) % 30;
        var e = ((2 * a) + (4 * b) - d + 34) % 7;
        var month = (d + e + 114) / 31;
        var day = ((d + e + 114) % 31) + 1;

        return new LocalDate(year, month, day, CalendarSystem.Julian).WithCalendar(CalendarSystem.Iso);
    }
}
