using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class ScheduleConstraintConfiguration : IEntityTypeConfiguration<ScheduleConstraint>
{
    public void Configure(EntityTypeBuilder<ScheduleConstraint> builder)
    {
        builder.ToTable("schedule_constraints");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Kind).HasConversion<string>().HasMaxLength(30);
        builder.Property(c => c.LoadLimitMw).HasPrecision(12, 3);
        builder.HasIndex(c => c.QueueId);
        builder.HasIndex(c => c.GridSectorId);
    }
}
