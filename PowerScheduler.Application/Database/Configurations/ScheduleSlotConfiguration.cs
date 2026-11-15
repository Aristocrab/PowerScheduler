using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class ScheduleSlotConfiguration : IEntityTypeConfiguration<ScheduleSlot>
{
    public void Configure(EntityTypeBuilder<ScheduleSlot> builder)
    {
        builder.ToTable("schedule_slots");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.LoadMw).HasPrecision(12, 3);
        builder.Ignore(s => s.Length);
        builder.HasIndex(s => new { s.ScheduleId, s.QueueId });
        builder.HasIndex(s => s.QueueId);
        builder.HasIndex(s => s.GridSectorId);
        // The public map and overview ask for slots that have not ended yet.
        builder.HasIndex(s => s.EndsAt);
    }
}
