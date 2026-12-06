using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class RegistrationsPageViewModel
{
    /// <summary>Adresteki tür: "atolyeler" ya da "etkinlikler".</summary>
    public string Kind { get; set; } = "";

    public RegistrationListDto List { get; set; } = new();

    public ManualRegistrationFormModel NewRegistration { get; set; } = new();

    /// <summary>"İptal et ve bildir" kutusundaki hazır mesaj.</summary>
    public string CancellationMessage { get; set; } = "";

    public string EditUrl => $"/admin/{Kind}/{List.TargetId}";
    public string BaseUrl => $"/admin/{Kind}/{List.TargetId}/kayitlar";
    public string Noun => List.Target == RegistrationTarget.Workshop ? "atölye" : "etkinlik";
}

public class ManualRegistrationFormModel
{
    [Display(Name = "Ad Soyad")]
    [Required(ErrorMessage = "Ad soyad yaz.")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter.")]
    public string FullName { get; set; } = "";

    [Display(Name = "E-posta")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yaz.")]
    [StringLength(150, ErrorMessage = "En fazla {1} karakter.")]
    public string? Email { get; set; }

    [Display(Name = "Telefon")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası yaz.")]
    [StringLength(20, ErrorMessage = "En fazla {1} karakter.")]
    public string? Phone { get; set; }

    [Display(Name = "Not")]
    [StringLength(500, ErrorMessage = "En fazla {1} karakter.")]
    public string? Note { get; set; }

    /// <summary>Kontenjan doluysa bekleme listesi yerine yine de onayla.</summary>
    public bool OverCapacity { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "Kişinin kayıt ve kişisel veri bilgilendirmesini kabul ettiğini onayla.")]
    public bool ConsentConfirmed { get; set; }

    public ManualRegistrationDto ToDto() => new()
    {
        FullName = FullName,
        Email = Email,
        Phone = Phone,
        Note = Note,
        OverCapacity = OverCapacity
    };
}
