using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class ScheduleCalculationJobConfiguration : IEntityTypeConfiguration<ScheduleCalculationJob>
{
    public void Configure(EntityTypeBuilder<ScheduleCalculationJob> builder)
    {
        builder.ToTable("schedule_calculation_jobs");
        builder.HasKey(j => j.Id);

        builder.Property(j => j.SolverKey).HasMaxLength(ScheduleCalculationJob.SolverKeyMaxLength).IsRequired();
        builder.Property(j => j.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(j => j.Error).HasMaxLength(ScheduleCalculationJob.ErrorMaxLength);
        builder.Property(j => j.Warnings).IsRequired();

        builder.HasIndex(j => j.ScheduleId);
        builder.HasIndex(j => j.Status);
    }
}
