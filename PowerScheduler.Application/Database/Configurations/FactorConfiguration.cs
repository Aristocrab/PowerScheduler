using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class FactorConfiguration : IEntityTypeConfiguration<Factor>
{
    public void Configure(EntityTypeBuilder<Factor> builder)
    {
        builder.ToTable("factors");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.Key).HasMaxLength(Factor.KeyMaxLength).IsRequired();
        builder.HasIndex(f => f.Key).IsUnique();
        builder.OwnsOne(f => f.Name, name =>
        {
            name.Property(n => n.Uk).HasColumnName("NameUk").HasMaxLength(LocalizedName.MaxLength).IsRequired();
            name.Property(n => n.En).HasColumnName("NameEn").HasMaxLength(LocalizedName.MaxLength).IsRequired();
        });
        builder.Navigation(f => f.Name).IsRequired();

        builder.HasOne(f => f.Weight)
            .WithOne()
            .HasForeignKey<FactorWeight>(w => w.FactorId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(f => f.Weight).AutoInclude();
    }
}
