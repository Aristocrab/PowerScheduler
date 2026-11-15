using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class RegionConfiguration : IEntityTypeConfiguration<Region>
{
    public void Configure(EntityTypeBuilder<Region> builder)
    {
        builder.ToTable("regions");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Name).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Code).HasMaxLength(50).IsRequired();
        builder.HasIndex(r => r.Code).IsUnique();
        builder.Property(r => r.CapacityMw).HasPrecision(12, 3);

        builder.HasMany(r => r.GridSectors)
            .WithOne()
            .HasForeignKey(x => x.RegionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.GridSectors).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(r => r.ConsumerQueues)
            .WithOne()
            .HasForeignKey(x => x.RegionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.ConsumerQueues).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
