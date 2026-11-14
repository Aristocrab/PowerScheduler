using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Database.Configurations;

public sealed class FactorWeightConfiguration : IEntityTypeConfiguration<FactorWeight>
{
    public void Configure(EntityTypeBuilder<FactorWeight> builder)
    {
        builder.ToTable("factor_weights");
        builder.HasKey(w => w.Id);

        builder.HasIndex(w => w.FactorId).IsUnique();
    }
}
