using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.Property(u => u.DisplayName).HasMaxLength(100).IsRequired();

        // Mevcut editörler önceki izinleriyle devam etsin. Sentinel -1: "izin yok" (0) da kaydedilebilsin,
        // EF onu "boş" sanıp varsayılanı yazmasın.
        builder.Property(u => u.Permissions)
            .HasDefaultValue(EditorPermissionSets.Default)
            .HasSentinel((EditorPermissions)(-1));
    }
}
