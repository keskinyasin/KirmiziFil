using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.Property(u => u.DisplayName).HasMaxLength(100).IsRequired();

        builder.Property(u => u.CalendarFeedToken).HasMaxLength(64);
        builder.HasIndex(u => u.CalendarFeedToken).IsUnique().HasFilter("[CalendarFeedToken] IS NOT NULL");

        // Mevcut editörler önceki izinleriyle devam etsin. Sentinel -1: "izin yok" (0) da kaydedilebilsin,
        // EF onu "boş" sanıp varsayılanı yazmasın.
        builder.Property(u => u.Permissions)
            .HasDefaultValue(EditorPermissionSets.Default)
            .HasSentinel((EditorPermissions)(-1));
    }
}
