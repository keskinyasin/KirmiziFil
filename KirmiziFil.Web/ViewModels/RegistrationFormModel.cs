using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;

namespace KirmiziFil.Web.ViewModels;

/// <summary>Atölye ve etkinlik kayıt formlarının ortak modeli.</summary>
public class RegistrationFormModel
{
    [Display(Name = "Ad Soyad")]
    [Required(ErrorMessage = "Lütfen adını ve soyadını yaz.")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter yazabilirsin.")]
    public string FullName { get; set; } = "";

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "Lütfen e-posta adresini yaz.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yaz.")]
    [StringLength(150, ErrorMessage = "En fazla {1} karakter yazabilirsin.")]
    public string Email { get; set; } = "";

    [Display(Name = "Telefon")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası yaz.")]
    [StringLength(20, ErrorMessage = "En fazla {1} karakter yazabilirsin.")]
    public string? Phone { get; set; }

    [Display(Name = "Not")]
    [StringLength(500, ErrorMessage = "En fazla {1} karakter yazabilirsin.")]
    public string? Note { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "Devam etmek için aydınlatma metnini okuduğunu işaretlemelisin.")]
    public bool ConsentAccepted { get; set; }

    /// <summary>Rezervasyon ücreti varsa "iade edilmez" kutusu (zorunluluğu controller kontrol eder).</summary>
    public bool DepositTermsAccepted { get; set; }

    /// <summary>Spam botları için gizli alan.</summary>
    public string? Website { get; set; }

    public RegistrationRequestDto ToDto()
    {
        return new RegistrationRequestDto
        {
            FullName = FullName,
            Email = Email,
            Phone = Phone,
            Note = Note,
            DepositTermsAccepted = DepositTermsAccepted
        };
    }
}
