using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class PushDeviceConfiguration : IEntityTypeConfiguration<PushDevice>
{
    public void Configure(EntityTypeBuilder<PushDevice> builder)
    {
        builder.Property(d => d.Endpoint).HasMaxLength(800).IsRequired();
        builder.Property(d => d.P256dh).HasMaxLength(200).IsRequired();
        builder.Property(d => d.Auth).HasMaxLength(100).IsRequired();
        builder.Property(d => d.DeviceName).HasMaxLength(100);

        builder.HasIndex(d => d.Endpoint).IsUnique();
        builder.HasIndex(d => d.UserId);

        // Kullanıcı silinirse cihazları da silinsin
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
