using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Web.ViewModels;

public class SuggestionPageViewModel
{
    public PageHeroViewModel Hero { get; set; } = new();

    public SuggestionFormModel Form { get; set; } = new();

    public bool SubmitSucceeded { get; set; }
}

public class SuggestionFormModel
{
    [Display(Name = "Adın")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter yazabilirsin.")]
    public string? Name { get; set; }

    [Display(Name = "E-posta")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yaz.")]
    [StringLength(150, ErrorMessage = "En fazla {1} karakter yazabilirsin.")]
    public string? Email { get; set; }

    [Display(Name = "Konu")]
    [Required(ErrorMessage = "Lütfen bir konu seç.")]
    public SuggestionTopic? Topic { get; set; }

    [Display(Name = "Mesajın")]
    [Required(ErrorMessage = "Lütfen mesajını yaz.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Mesajın {2} ile {1} karakter arasında olmalı.")]
    public string Message { get; set; } = "";

    [Range(typeof(bool), "true", "true", ErrorMessage = "Devam etmek için aydınlatma metnini okuduğunu işaretlemelisin.")]
    public bool ConsentAccepted { get; set; }

    /// <summary>Gizli alan: doluysa gönderen büyük olasılıkla bir bot.</summary>
    public string? Website { get; set; }

    public SuggestionCreateDto ToDto() => new()
    {
        Name = Name,
        Email = Email,
        Topic = Topic ?? SuggestionTopic.General,
        Message = Message
    };
}
