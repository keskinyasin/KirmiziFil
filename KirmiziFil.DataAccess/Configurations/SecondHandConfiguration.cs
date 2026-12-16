using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class SecondHandItemConfiguration : IEntityTypeConfiguration<SecondHandItem>
{
    public void Configure(EntityTypeBuilder<SecondHandItem> builder)
    {
        builder.Property(i => i.Title).HasMaxLength(120).IsRequired();
        builder.Property(i => i.TitleEn).HasMaxLength(120);
        builder.Property(i => i.Description).HasMaxLength(1000);
        builder.Property(i => i.DescriptionEn).HasMaxLength(1000);
        builder.Property(i => i.Category).HasMaxLength(60).IsRequired();
        builder.Property(i => i.Size).HasMaxLength(40);
        builder.Property(i => i.Condition).HasMaxLength(40);
        builder.Property(i => i.Price).HasPrecision(10, 2);
        builder.Property(i => i.AdminNote).HasMaxLength(500);
        builder.Property(i => i.ImageUrl).HasMaxLength(300);
        builder.Property(i => i.ImageFocus).HasMaxLength(20);

        builder.HasIndex(i => new { i.Status, i.CreatedAt });
    }
}

public class SecondHandDonationConfiguration : IEntityTypeConfiguration<SecondHandDonation>
{
    public void Configure(EntityTypeBuilder<SecondHandDonation> builder)
    {
        builder.Property(d => d.FullName).HasMaxLength(100).IsRequired();
        builder.Property(d => d.Phone).HasMaxLength(20);
        builder.Property(d => d.Email).HasMaxLength(150);
        builder.Property(d => d.ItemKind).HasMaxLength(60).IsRequired();
        builder.Property(d => d.Description).HasMaxLength(1000).IsRequired();
        builder.Property(d => d.PhotoPath).HasMaxLength(200);
        builder.Property(d => d.AdminNote).HasMaxLength(1000);

        builder.HasIndex(d => new { d.Status, d.CreatedAt });
    }
}
