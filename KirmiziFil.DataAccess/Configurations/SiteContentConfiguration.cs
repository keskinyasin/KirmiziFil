using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class SiteContentConfiguration : IEntityTypeConfiguration<SiteContent>
{
    public void Configure(EntityTypeBuilder<SiteContent> builder)
    {
        builder.ToTable("SiteContents");

        builder.Property(c => c.Key).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Value).HasMaxLength(4000).IsRequired();

        builder.HasIndex(c => c.Key).IsUnique();
    }
}
