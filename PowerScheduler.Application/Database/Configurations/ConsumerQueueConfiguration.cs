using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class ConsumerQueueConfiguration : IEntityTypeConfiguration<ConsumerQueue>
{
    public void Configure(EntityTypeBuilder<ConsumerQueue> builder)
    {
        builder.ToTable("consumer_queues");
        builder.HasKey(q => q.Id);

        builder.Property(q => q.Name).HasMaxLength(200).IsRequired();
        builder.Property(q => q.Priority).HasConversion<string>().HasMaxLength(20);
        builder.Property(q => q.LoadMw).HasPrecision(12, 3);

        builder.HasOne<GridSector>()
            .WithMany()
            .HasForeignKey(q => q.GridSectorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(q => new { q.GridSectorId, q.Number }).IsUnique();
    }
}
