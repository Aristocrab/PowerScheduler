using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class ScheduleConfiguration : IEntityTypeConfiguration<Schedule>
{
    public void Configure(EntityTypeBuilder<Schedule> builder)
    {
        builder.ToTable("schedules");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(s => s.RegionId);
        builder.HasIndex(s => s.Status);

        builder.Ignore(s => s.Violations);

        builder.HasMany(s => s.Slots)
            .WithOne()
            .HasForeignKey(slot => slot.ScheduleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Slots).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(s => s.Constraints)
            .WithOne()
            .HasForeignKey(c => c.ScheduleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Constraints).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
