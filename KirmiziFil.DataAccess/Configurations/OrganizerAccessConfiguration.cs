using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class OrganizerAccessConfiguration : IEntityTypeConfiguration<OrganizerAccess>
{
    public void Configure(EntityTypeBuilder<OrganizerAccess> builder)
    {
        builder.Property(a => a.FullName).HasMaxLength(100).IsRequired();
        builder.Property(a => a.Email).HasMaxLength(150).IsRequired();
        builder.Property(a => a.Phone).HasMaxLength(20);
        builder.Property(a => a.TokenHash).HasMaxLength(64).IsRequired();

        builder.HasIndex(a => a.TokenHash).IsUnique();
        builder.HasIndex(a => new { a.Target, a.TargetId });
    }
}

public class OrganizerMessageConfiguration : IEntityTypeConfiguration<OrganizerMessage>
{
    public void Configure(EntityTypeBuilder<OrganizerMessage> builder)
    {
        builder.Property(m => m.Subject).HasMaxLength(150).IsRequired();

        builder.HasOne<OrganizerAccess>()
            .WithMany()
            .HasForeignKey(m => m.OrganizerAccessId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(m => new { m.OrganizerAccessId, m.CreatedAt });
    }
}
