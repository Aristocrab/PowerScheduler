using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class PluginSettingValueConfiguration : IEntityTypeConfiguration<PluginSettingValue>
{
    public void Configure(EntityTypeBuilder<PluginSettingValue> builder)
    {
        builder.ToTable("plugin_setting_values");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Key).HasMaxLength(PluginSettingValue.KeyMaxLength).IsRequired();
        builder.Property(s => s.Value).HasMaxLength(PluginSettingValue.ValueMaxLength).IsRequired();
        builder.HasIndex(s => new { s.PluginId, s.Key }).IsUnique();

        // Removing a plugin removes its values too.
        builder.HasOne<Plugin>().WithMany().HasForeignKey(s => s.PluginId).OnDelete(DeleteBehavior.Cascade);
    }
}
