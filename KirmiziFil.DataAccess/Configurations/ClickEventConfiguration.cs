using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class ClickEventConfiguration : IEntityTypeConfiguration<ClickEvent>
{
    public void Configure(EntityTypeBuilder<ClickEvent> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(60).IsRequired();
        builder.Property(c => c.Path).HasMaxLength(300).IsRequired();
        builder.Property(c => c.VisitorHash).HasMaxLength(64).IsRequired();

        builder.HasIndex(c => c.CreatedAt);
    }
}
