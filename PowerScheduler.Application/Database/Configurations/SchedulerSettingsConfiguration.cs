using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class SchedulerSettingsConfiguration : IEntityTypeConfiguration<SchedulerSettings>
{
    public void Configure(EntityTypeBuilder<SchedulerSettings> builder)
    {
        builder.ToTable("scheduler_settings");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.ActiveSolverKey).HasMaxLength(SchedulerSettings.SolverKeyMaxLength).IsRequired();
        builder.Property(s => s.AiBaseUrl).HasMaxLength(SchedulerSettings.UrlMaxLength);
        builder.Property(s => s.AiModel).HasMaxLength(SchedulerSettings.ModelMaxLength);
        builder.Ignore(s => s.AiConfigured);
        builder.Property(s => s.AiApiKeyProtected).HasMaxLength(2000);
        builder.Property(s => s.HorizonDays).HasDefaultValue(SchedulerSettings.DefaultHorizonDays);
        builder.Property(s => s.SlotLengthMinutes).HasDefaultValue(SchedulerSettings.DefaultSlotLengthMinutes);
        builder.Property(s => s.AutoGenerationEnabled).HasDefaultValue(true);
        builder.Property(s => s.AllowCriticalCuts).HasDefaultValue(true);
        builder.Ignore(s => s.AiApiKeyConfigured);
    }
}
