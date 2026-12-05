using System.ComponentModel.DataAnnotations;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class LoginFormModel
{
    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "E-posta adresini yaz.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yaz.")]
    public string Email { get; set; } = "";

    [Display(Name = "Şifre")]
    [Required(ErrorMessage = "Şifreni yaz.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Beni hatırla")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class ChangePasswordFormModel
{
    [Display(Name = "Mevcut şifre")]
    [Required(ErrorMessage = "Mevcut şifreni yaz.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = "";

    [Display(Name = "Yeni şifre")]
    [Required(ErrorMessage = "Yeni şifreni yaz.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre en az {2} karakter olmalı.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = "";

    [Display(Name = "Yeni şifre (tekrar)")]
    [Required(ErrorMessage = "Yeni şifreni tekrar yaz.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}
