using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class WorkshopRegistrationConfiguration : IEntityTypeConfiguration<WorkshopRegistration>
{
    public void Configure(EntityTypeBuilder<WorkshopRegistration> builder)
    {
        builder.Property(r => r.FullName).HasMaxLength(100).IsRequired();
        builder.Property(r => r.Email).HasMaxLength(150);
        builder.Property(r => r.Phone).HasMaxLength(20);
        builder.Property(r => r.Note).HasMaxLength(500);
        builder.Property(r => r.CancelledBy).HasMaxLength(10);
        builder.Property(r => r.Language).HasMaxLength(5);
        builder.Property(r => r.DepositAmount).HasPrecision(10, 2);

        // Süresi dolan ödemeleri bulmak için
        builder.HasIndex(r => new { r.Status, r.PaymentDueAt });
        builder.Property(r => r.Source).HasMaxLength(20).IsRequired().HasDefaultValue(RegistrationSources.Site);

        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        // Aynı e-posta, iptal edilmemiş ikinci bir kayıt oluşturamaz
        builder.HasIndex(r => new { r.WorkshopId, r.Email })
            .IsUnique()
            .HasFilter("[Status] <> 'Cancelled' AND [Email] IS NOT NULL");

        builder.HasIndex(r => r.Status);
    }
}
