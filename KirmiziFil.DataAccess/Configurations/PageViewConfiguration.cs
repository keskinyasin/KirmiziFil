using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class PageViewConfiguration : IEntityTypeConfiguration<PageView>
{
    public void Configure(EntityTypeBuilder<PageView> builder)
    {
        builder.Property(p => p.Path).HasMaxLength(300).IsRequired();
        builder.Property(p => p.VisitorHash).HasMaxLength(64).IsRequired();
        builder.Property(p => p.Source).HasMaxLength(60).IsRequired();
        builder.Property(p => p.Device).HasConversion<string>().HasMaxLength(10);

        builder.HasIndex(p => p.CreatedAt);
        builder.HasIndex(p => new { p.Path, p.CreatedAt });
    }
}
