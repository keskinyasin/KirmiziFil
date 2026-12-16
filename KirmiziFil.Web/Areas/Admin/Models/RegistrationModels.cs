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

    /// <summary>Kayıt listesini gizli bağlantıyla görebilen düzenleyenler.</summary>
    public List<OrganizerAccessDto> Organizers { get; set; } = new();

    public OrganizerAccessFormModel NewOrganizer { get; set; } = new();

    /// <summary>Az önce oluşturulan/yenilenen bağlantı: yalnızca bu sayfa gösteriminde görünür.</summary>
    public OrganizerLinkResultDto? NewLink { get; set; }

    public string EditUrl => $"/admin/{Kind}/{List.TargetId}";
    public string BaseUrl => $"/admin/{Kind}/{List.TargetId}/kayitlar";
    public string Noun => ActivityKinds.Noun(List.Target, List.IsCourse);
}

public class OrganizerAccessFormModel
{
    [Display(Name = "Ad Soyad")]
    [Required(ErrorMessage = "Düzenleyenin adını yaz.")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter.")]
    public string FullName { get; set; } = "";

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "Düzenleyenin e-posta adresini yaz; bağlantı ve katılımcı yanıtları buraya gelir.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yaz.")]
    [StringLength(150, ErrorMessage = "En fazla {1} karakter.")]
    public string Email { get; set; } = "";

    [Display(Name = "Telefon")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası yaz.")]
    [StringLength(20, ErrorMessage = "En fazla {1} karakter.")]
    public string? Phone { get; set; }

    [Display(Name = "Son geçerlilik günü")]
    [DataType(DataType.Date)]
    public DateTime? ExpiresAt { get; set; }

    public OrganizerAccessCreateDto ToDto() => new()
    {
        FullName = FullName,
        Email = Email,
        Phone = Phone,
        ExpiresAt = ExpiresAt
    };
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
