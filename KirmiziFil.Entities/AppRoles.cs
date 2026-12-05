namespace KirmiziFil.Entities;

/// <summary>Admin paneli rolleri.</summary>
public static class AppRoles
{
    /// <summary>Her şeyi yönetir; kullanıcı ekleyip çıkarabilir.</summary>
    public const string Admin = "Admin";

    /// <summary>İçerik düzenler (metinler, blog…); kullanıcıları yönetemez.</summary>
    public const string Editor = "Editor";

    /// <summary>[Authorize(Roles = ...)] için: panele girebilen tüm roller.</summary>
    public const string PanelUsers = Admin + "," + Editor;

    public static readonly IReadOnlyList<string> All = new[] { Admin, Editor };
}
