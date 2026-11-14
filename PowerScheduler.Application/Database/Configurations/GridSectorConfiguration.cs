using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class GridSectorConfiguration : IEntityTypeConfiguration<GridSector>
{
    public void Configure(EntityTypeBuilder<GridSector> builder)
    {
        builder.ToTable("grid_sectors");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.CapacityMw).HasPrecision(12, 3);
    }
}
