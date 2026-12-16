using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Web.ViewModels;

public class CommunityApplicationFormModel
{
    [Display(Name = "Ad Soyad")]
    [Required(ErrorMessage = "Lütfen adını ve soyadını yaz.")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter yazabilirsin.")]
    public string FullName { get; set; } = "";

    [Display(Name = "Telefon")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası yaz.")]
    [StringLength(20, ErrorMessage = "En fazla {1} karakter yazabilirsin.")]
    public string? Phone { get; set; }

    [Display(Name = "E-posta")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yaz.")]
    [StringLength(150, ErrorMessage = "En fazla {1} karakter yazabilirsin.")]
    public string? Email { get; set; }

    public List<string> Areas { get; set; } = new();

    public string? Availability { get; set; }

    public string? Plan { get; set; }

    [StringLength(1500, ErrorMessage = "En fazla {1} karakter yazabilirsin.")]
    public string? Message { get; set; }

    /// <summary>Gönüllü Taahhütnamesi (yalnızca gönüllü başvurusunda zorunlu).</summary>
    public bool CommitmentAccepted { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "Devam etmek için aydınlatma metnini okuduğunu işaretlemelisin.")]
    public bool ConsentAccepted { get; set; }

    /// <summary>Spam botları için gizli alan.</summary>
    public string? Website { get; set; }

    public CommunityApplicationCreateDto ToDto(CommunityApplicationType type) => new()
    {
        Type = type,
        FullName = FullName,
        Phone = Phone,
        Email = Email,
        Areas = Areas,
        Availability = Availability,
        Plan = Plan,
        Message = Message,
        CommitmentAccepted = CommitmentAccepted
    };
}

public class CommunityPageViewModel
{
    public PageHeroViewModel Hero { get; set; } = new();
    public string? GroupLink { get; set; }
    public NewsletterBoxViewModel Newsletter { get; set; } = new();
}

public class CommunityFormPageViewModel
{
    public CommunityApplicationType Type { get; set; }
    public CommunityApplicationFormModel Form { get; set; } = new();
    public IReadOnlyList<string> Areas { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Availabilities { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Plans { get; set; } = Array.Empty<string>();
    public bool SubmitSucceeded { get; set; }
}

/// <summary>Uzun metin sayfaları: manifesto, taahhütname, KVKK, gizlilik, kullanım şartları.</summary>
public class TextPageViewModel
{
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
    public IReadOnlyDictionary<string, string>? Values { get; set; }
    public string? Eyebrow { get; set; }

    /// <summary>Sayfanın altındaki bağlantılar (örn. diğer yasal metinler).</summary>
    public List<(string Url, string Text)> Links { get; set; } = new();
}
