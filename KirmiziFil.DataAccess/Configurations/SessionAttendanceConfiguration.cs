using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class SessionAttendanceConfiguration : IEntityTypeConfiguration<SessionAttendance>
{
    public void Configure(EntityTypeBuilder<SessionAttendance> builder)
    {
        builder.HasIndex(a => new { a.SessionId, a.RegistrationId }).IsUnique();
        builder.HasIndex(a => a.RegistrationId);

        // Ders silinince o dersin yoklaması da silinir.
        builder.HasOne<WorkshopSession>()
            .WithMany()
            .HasForeignKey(a => a.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Kayıtlar silinmez (iptal edilir); SQL Server'da çift zincirleme silme yolu olmasın diye kısıtlı.
        builder.HasOne<WorkshopRegistration>()
            .WithMany()
            .HasForeignKey(a => a.RegistrationId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
