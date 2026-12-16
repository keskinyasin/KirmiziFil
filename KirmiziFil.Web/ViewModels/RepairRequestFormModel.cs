using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;

namespace KirmiziFil.Web.ViewModels;

public class RepairRequestFormModel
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

    [Display(Name = "Eşya Türü")]
    [Required(ErrorMessage = "Lütfen bir eşya türü seç.")]
    public string ItemCategory { get; set; } = "";

    [Display(Name = "Eşya")]
    [Required(ErrorMessage = "Lütfen onarılacak eşyayı yaz.")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter yazabilirsin.")]
    public string ItemName { get; set; } = "";

    [Display(Name = "Sorun")]
    [Required(ErrorMessage = "Lütfen sorunu kısaca anlat.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Sorunu {2}–{1} karakter arasında anlat.")]
    public string ProblemDescription { get; set; } = "";

    [Display(Name = "Etkinlik")]
    public int? EventId { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "Devam etmek için aydınlatma metnini okuduğunu işaretlemelisin.")]
    public bool ConsentAccepted { get; set; }

    /// <summary>Spam botları için gizli alan. Gerçek kullanıcılar bunu görmez ve boş bırakır.</summary>
    public string? Website { get; set; }

    public RepairRequestCreateDto ToDto()
    {
        return new RepairRequestCreateDto
        {
            FullName = FullName,
            Email = Email,
            Phone = Phone,
            ItemCategory = ItemCategory,
            ItemName = ItemName,
            ProblemDescription = ProblemDescription,
            EventId = EventId
        };
    }
}
