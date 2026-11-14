using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Factors.BuiltIn;

public sealed class PublicHolidaysFactor : IScheduleFactor
{
    public const string FactorKey = "public-holidays";

    private readonly AppDbContext _db;

    public PublicHolidaysFactor(AppDbContext db)
    {
        _db = db;
    }

    public string Key => FactorKey;

    public string DisplayName => "Public holidays";

    public double DefaultWeight => 0.6;

    public async Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken)
    {
        var slotDates = context.Slots
            .Select(slot => (slot.Index, Date: SlotTime.LocalMidpoint(slot, context.TimeZone).Date))
            .ToList();

        var holidayDates = new HashSet<LocalDate>();
        if (slotDates.Count > 0)
        {
            var from = slotDates.Min(s => s.Date);
            var to = slotDates.Max(s => s.Date);
            var dates = await _db.PublicHolidays
                .AsNoTracking()
                .Where(h => h.Date >= from && h.Date <= to
                            && (h.RegionId == null || h.RegionId == context.RegionId))
                .Select(h => h.Date)
                .ToListAsync(cancellationToken);
            holidayDates.UnionWith(dates);
        }

        return new FactorResult
        {
            FactorKey = Key,
            Scores = slotDates
                .Select(s => new SlotScore
                {
                    SlotIndex = s.Index,
                    Tolerance = holidayDates.Contains(s.Date) ? 1.0 : 0.0
                })
                .ToList()
        };
    }
}
