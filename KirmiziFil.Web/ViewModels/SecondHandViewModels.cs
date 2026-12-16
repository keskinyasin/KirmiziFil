using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KirmiziFil.Web.ViewModels;

public class SecondHandPageViewModel
{
    public PageHeroViewModel Hero { get; set; } = new();
    public List<SecondHandCard> Items { get; set; } = new();

    /// <summary>Vitrinde ürünü olan kategoriler (ürün sayısıyla).</summary>
    public List<(string Name, int Count)> Categories { get; set; } = new();
    public string? SelectedCategory { get; set; }
    public int TotalCount { get; set; }

    public EventsViewModel SwapEvents { get; set; } = new();

    public SecondHandDonationFormModel Form { get; set; } = new();
    public List<SelectListItem> KindOptions { get; set; } = new();
    public bool SubmitSucceeded { get; set; }

    /// <summary>Ayırtma numarası ayarlı mı (değilse "mekâna uğra" yazar).</summary>
    public bool CanReserve { get; set; }
}

public class SecondHandCard
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string Category { get; set; } = "";
    public string? Size { get; set; }
    public string? Condition { get; set; }
    public string PriceText { get; set; } = "";
    public SecondHandStatus Status { get; set; }
    public CoverImageViewModel? Cover { get; set; }
    public bool IsTurkishOnly { get; set; }

    /// <summary>WhatsApp'ta hazır mesajla açılan "Ayırt / sor" bağlantısı (numara yoksa null).</summary>
    public string? ReserveUrl { get; set; }

    public string Anchor => "urun-" + Id;
}

public class SecondHandDonationFormModel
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

    [Display(Name = "Ne bağışlamak istiyorsun?")]
    [Required(ErrorMessage = "Lütfen bir tür seç.")]
    public string ItemKind { get; set; } = "";

    [Display(Name = "Açıklama")]
    [Required(ErrorMessage = "Lütfen kısaca anlat.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "{2}–{1} karakter arasında anlat.")]
    public string Description { get; set; } = "";

    [Range(typeof(bool), "true", "true", ErrorMessage = "Devam etmek için aydınlatma metnini okuduğunu işaretlemelisin.")]
    public bool ConsentAccepted { get; set; }

    /// <summary>Spam botları için gizli alan.</summary>
    public string? Website { get; set; }

    public SecondHandDonationCreateDto ToDto(string? photoPath) => new()
    {
        FullName = FullName,
        Phone = Phone,
        Email = Email,
        ItemKind = ItemKind,
        Description = Description,
        PhotoPath = photoPath
    };
}
