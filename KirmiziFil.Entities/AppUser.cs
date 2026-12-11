using Microsoft.AspNetCore.Identity;

namespace KirmiziFil.Entities;

/// <summary>Admin paneline giriş yapan kullanıcı (yönetici veya editör).</summary>
public class AppUser : IdentityUser<int>
{
    /// <summary>Panelde görünen ad, örn. "Ayşe Yılmaz".</summary>
    public string DisplayName { get; set; } = "";

    public DateTime CreatedAt { get; set; }

    public DateTime? LastLoginAt { get; set; }

    /// <summary>Editörün izinleri (yöneticide dikkate alınmaz).</summary>
    public EditorPermissions Permissions { get; set; } = EditorPermissionSets.Default;

    /// <summary>Kişiye özel takvim aboneliği bağlantısının anahtarı (Google Takvim vb.). Boşsa abonelik yok.</summary>
    public string? CalendarFeedToken { get; set; }
}
