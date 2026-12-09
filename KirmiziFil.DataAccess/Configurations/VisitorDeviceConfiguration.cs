using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class VisitorDeviceConfiguration : IEntityTypeConfiguration<VisitorDevice>
{
    public void Configure(EntityTypeBuilder<VisitorDevice> builder)
    {
        builder.Property(d => d.Endpoint).HasMaxLength(800).IsRequired();
        builder.Property(d => d.P256dh).HasMaxLength(200).IsRequired();
        builder.Property(d => d.Auth).HasMaxLength(100).IsRequired();
        builder.Property(d => d.DeviceName).HasMaxLength(100);
        builder.Property(d => d.Email).HasMaxLength(256);

        builder.HasIndex(d => d.Endpoint).IsUnique();
        builder.HasIndex(d => d.Email);

        builder.HasMany(d => d.Links)
            .WithOne(l => l.Device)
            .HasForeignKey(l => l.VisitorDeviceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class VisitorDeviceLinkConfiguration : IEntityTypeConfiguration<VisitorDeviceLink>
{
    public void Configure(EntityTypeBuilder<VisitorDeviceLink> builder)
    {
        builder.Property(l => l.Email).HasMaxLength(256).IsRequired();

        builder.HasIndex(l => new { l.VisitorDeviceId, l.IsEvent, l.ActivityId }).IsUnique();
        builder.HasIndex(l => new { l.IsEvent, l.ActivityId, l.Email });
    }
}

public class ReminderLogConfiguration : IEntityTypeConfiguration<ReminderLog>
{
    public void Configure(EntityTypeBuilder<ReminderLog> builder)
    {
        builder.Property(r => r.Kind).HasMaxLength(10).IsRequired();
        builder.Property(r => r.Channel).HasMaxLength(10).IsRequired();

        // Aynı hatırlatma bir kez
        builder.HasIndex(r => new { r.IsEvent, r.RegistrationId, r.SessionId, r.Kind }).IsUnique();
    }
}
