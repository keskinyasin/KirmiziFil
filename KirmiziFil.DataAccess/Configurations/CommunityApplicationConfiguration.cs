using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class CommunityApplicationConfiguration : IEntityTypeConfiguration<CommunityApplication>
{
    public void Configure(EntityTypeBuilder<CommunityApplication> builder)
    {
        builder.Property(a => a.FullName).HasMaxLength(100).IsRequired();
        builder.Property(a => a.Phone).HasMaxLength(20);
        builder.Property(a => a.Email).HasMaxLength(150);
        builder.Property(a => a.Areas).HasMaxLength(300);
        builder.Property(a => a.Availability).HasMaxLength(200);
        builder.Property(a => a.Plan).HasMaxLength(60);
        builder.Property(a => a.Message).HasMaxLength(1500);
        builder.Property(a => a.AdminNote).HasMaxLength(1000);

        builder.HasIndex(a => new { a.Type, a.Status, a.CreatedAt });
    }
}
