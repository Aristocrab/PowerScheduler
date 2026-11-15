using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class PluginConfiguration : IEntityTypeConfiguration<Plugin>
{
    public void Configure(EntityTypeBuilder<Plugin> builder)
    {
        builder.ToTable("plugins");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.FileName).HasMaxLength(Plugin.FileNameMaxLength).IsRequired();
        builder.HasIndex(p => p.FileName).IsUnique();
        builder.Property(p => p.Name).HasMaxLength(Plugin.NameMaxLength).IsRequired();
        builder.Property(p => p.Version).HasMaxLength(Plugin.VersionMaxLength).IsRequired();
        builder.Property(p => p.LoadError).HasMaxLength(Plugin.ErrorMaxLength);
        builder.Property(p => p.FactorKeys).IsRequired();
        builder.Property(p => p.SolverKeys).IsRequired();
        builder.Property(p => p.IsBuiltIn).HasDefaultValue(false);
    }
}
