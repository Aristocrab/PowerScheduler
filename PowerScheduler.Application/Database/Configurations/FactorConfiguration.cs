using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class FactorConfiguration : IEntityTypeConfiguration<Factor>
{
    public void Configure(EntityTypeBuilder<Factor> builder)
    {
        builder.ToTable("factors");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.Key).HasMaxLength(Factor.KeyMaxLength).IsRequired();
        builder.HasIndex(f => f.Key).IsUnique();
        builder.Property(f => f.DisplayName).HasMaxLength(200).IsRequired();

        builder.HasOne(f => f.Weight)
            .WithOne()
            .HasForeignKey<FactorWeight>(w => w.FactorId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(f => f.Weight).AutoInclude();
    }
}
