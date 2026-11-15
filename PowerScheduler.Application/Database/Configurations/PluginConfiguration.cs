using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class PluginConfiguration : IEntityTypeConfiguration<Plugin>
{
    public void Configure(EntityTypeBuilder<Plugin> builder)
    {
        builder.ToTable("plugins");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.FileName).HasMaxLength(Plugin.FileNameMaxLength).IsRequired();
        builder.HasIndex(p => p.FileName).IsUnique();
        builder.OwnsOne(p => p.Name, name =>
        {
            name.Property(n => n.Uk).HasColumnName("NameUk").HasMaxLength(LocalizedName.MaxLength).IsRequired();
            name.Property(n => n.En).HasColumnName("NameEn").HasMaxLength(LocalizedName.MaxLength).IsRequired();
        });
        builder.Navigation(p => p.Name).IsRequired();
        builder.Property(p => p.Version).HasMaxLength(Plugin.VersionMaxLength).IsRequired();
        builder.Property(p => p.LoadError).HasMaxLength(Plugin.ErrorMaxLength);
        builder.Property(p => p.FactorKeys).IsRequired();
        builder.Property(p => p.SolverKeys).IsRequired();
        builder.Property(p => p.IsBuiltIn).HasDefaultValue(false);
    }
}
