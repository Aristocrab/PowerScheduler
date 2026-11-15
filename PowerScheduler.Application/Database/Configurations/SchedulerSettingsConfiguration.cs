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
        builder.Property(s => s.AiApiKeyProtected).HasMaxLength(2000);
        builder.Ignore(s => s.AiApiKeyConfigured);
    }
}
