using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class UsersPageViewModel
{
    public IReadOnlyList<UserDto> Users { get; set; } = Array.Empty<UserDto>();
    public int CurrentUserId { get; set; }
    public UserCreateFormModel NewUser { get; set; } = new();
}

public class UserCreateFormModel
{
    [Display(Name = "Ad Soyad")]
    [Required(ErrorMessage = "Ad soyad yaz.")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter.")]
    public string DisplayName { get; set; } = "";

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "E-posta adresini yaz.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yaz.")]
    [StringLength(150, ErrorMessage = "En fazla {1} karakter.")]
    public string Email { get; set; } = "";

    [Display(Name = "Geçici şifre")]
    [Required(ErrorMessage = "Bir şifre belirle.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre en az {2} karakter olmalı.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Rol")]
    [Required(ErrorMessage = "Bir rol seç.")]
    public string Role { get; set; } = AppRoles.Editor;

    /// <summary>Editör izinleri (kutucuklar).</summary>
    public List<EditorPermissions> Permissions { get; set; } =
        KirmiziFil.Business.Identity.EditorPermissionCatalog.Items
            .Where(i => (EditorPermissionSets.Default & i.Value) == i.Value)
            .Select(i => i.Value)
            .ToList();

    public UserCreateDto ToDto() => new()
    {
        DisplayName = DisplayName,
        Email = Email,
        Password = Password,
        Role = Role,
        Permissions = KirmiziFil.Business.Identity.EditorPermissionCatalog.Combine(Permissions)
    };
}

public static class RoleNames
{
    public static string Display(string role) => role switch
    {
        AppRoles.Admin => "Yönetici",
        AppRoles.Editor => "Editör",
        _ => role
    };

    public static string Description(string role) => role switch
    {
        AppRoles.Admin => "Her şeyi yönetir, kullanıcı ekler",
        AppRoles.Editor => "Metinleri ve içerikleri düzenler",
        _ => ""
    };
}
