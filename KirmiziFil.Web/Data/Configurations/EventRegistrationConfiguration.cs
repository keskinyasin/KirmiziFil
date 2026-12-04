using KirmiziFil.Web.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.Web.Data.Configurations;

public class EventRegistrationConfiguration : IEntityTypeConfiguration<EventRegistration>
{
    public void Configure(EntityTypeBuilder<EventRegistration> builder)
    {
        builder.Property(r => r.FullName).HasMaxLength(100).IsRequired();
        builder.Property(r => r.Email).HasMaxLength(150).IsRequired();
        builder.Property(r => r.Phone).HasMaxLength(20);
        builder.Property(r => r.Note).HasMaxLength(500);

        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        // Aynı e-posta, iptal edilmemiş ikinci bir kayıt oluşturamaz
        builder.HasIndex(r => new { r.EventId, r.Email })
            .IsUnique()
            .HasFilter("[Status] <> 'Cancelled'");

        builder.HasIndex(r => r.Status);
    }
}
