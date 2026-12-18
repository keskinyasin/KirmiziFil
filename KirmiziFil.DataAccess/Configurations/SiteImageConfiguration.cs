using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class SiteImageConfiguration : IEntityTypeConfiguration<SiteImage>
{
    public void Configure(EntityTypeBuilder<SiteImage> builder)
    {
        builder.Property(i => i.Key).HasMaxLength(60).IsRequired();
        builder.Property(i => i.Url).HasMaxLength(300).IsRequired();
        builder.HasIndex(i => i.Key).IsUnique();
    }
}
