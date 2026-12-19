using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class EventListViewModel
{
    public IReadOnlyList<EventAdminListItemDto> AllItems { get; set; } = Array.Empty<EventAdminListItemDto>();
    public IReadOnlyList<EventAdminListItemDto> Items { get; set; } = Array.Empty<EventAdminListItemDto>();
    public ContentState? Filter { get; set; }

    public int CountOf(ContentState state) => AllItems.Count(i => i.State == state);
}

public class EventEditViewModel
{
    public int? Id { get; set; }
    public EventFormModel Form { get; set; } = new();
    public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();
    public ReviewPanelViewModel Review { get; set; } = new();
    public string? LiveUrl { get; set; }
    public int Confirmed { get; set; }
    public int Waitlisted { get; set; }

    /// <summary>Aynı saatte başka buluşma varsa uyarı.</summary>
    public ConflictPanelViewModel? Conflicts { get; set; }
}

public class EventFormModel
{
    /// <summary>
    /// Çakışma uyarısında "yine de kaydet" işaretlenen çakışmalar (anahtarları, virgülle).
    /// Tarih değişip yeni bir çakışma çıkarsa yeniden sorulur.
    /// </summary>
    public string? AcknowledgedConflicts { get; set; }

    [Display(Name = "Etkinlik adı")]
    [Required(ErrorMessage = "Etkinliğin adını yaz.")]
    [StringLength(150, ErrorMessage = "En fazla {1} karakter.")]
    public string Title { get; set; } = "";

    [Display(Name = "Adres")]
    [StringLength(180, ErrorMessage = "En fazla {1} karakter.")]
    public string? Slug { get; set; }

    [Display(Name = "Kategori")]
    [Required(ErrorMessage = "Bir kategori seç ya da yaz.")]
    [StringLength(40, ErrorMessage = "En fazla {1} karakter.")]
    public string Category { get; set; } = "";

    [Display(Name = "Kısa tanıtım")]
    [Required(ErrorMessage = "Kartlarda görünecek kısa bir tanıtım yaz.")]
    [StringLength(300, ErrorMessage = "En fazla {1} karakter.")]
    public string Summary { get; set; } = "";

    [Display(Name = "Açıklama")]
    [StringLength(6000, ErrorMessage = "En fazla {1} karakter.")]
    public string? Description { get; set; }

    [Display(Name = "Başlangıç")]
    [Required(ErrorMessage = "Başlangıç tarihi ve saatini seç.")]
    public DateTime? StartDate { get; set; }

    [Display(Name = "Bitiş")]
    public DateTime? EndDate { get; set; }

    [Display(Name = "Yer")]
    [StringLength(200, ErrorMessage = "En fazla {1} karakter.")]
    public string? Location { get; set; }

    [Display(Name = "Ücret (TL)")]
    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 arasında olmalı (ücretsizse 0).")]
    public decimal Price { get; set; }

    [Display(Name = "Rezervasyon ücreti (TL)")]
    [Range(0, 100000, ErrorMessage = "Rezervasyon ücreti 0 ile 100.000 arasında olmalı (yoksa boş bırak).")]
    public decimal? DepositAmount { get; set; }

    [Display(Name = "Taksit sayısı")]
    [Range(2, 24, ErrorMessage = "Taksit sayısı 2 ile 24 arasında olmalı (taksit yoksa boş bırak).")]
    public int? InstallmentCount { get; set; }

    /// <summary>false: "Kayıt gerekmez", true: "Kayıt alınsın".</summary>
    public bool RequiresRegistration { get; set; }

    [Display(Name = "Kontenjan")]
    [Range(1, 5000, ErrorMessage = "Kontenjan 1 ile 5000 arasında olmalı.")]
    public int? Capacity { get; set; }

    /// <summary>Kayıt alınıyor ama kontenjan yok (herkes onaylı).</summary>
    [Display(Name = "Sınırsız")]
    public bool UnlimitedCapacity { get; set; }

    [StringLength(300)]
    public string? ImageUrl { get; set; }

    /// <summary>true: "Tam sığdır", false: "Doldur".</summary>
    public bool ImageContain { get; set; }

    [StringLength(20)]
    public string? ImageFocus { get; set; }

    [Display(Name = "En az katılımcı")]
    [Range(1, 1000, ErrorMessage = "En az katılımcı 1 ile 1000 arasında olmalı (kural istemiyorsan boş bırak).")]
    public int? MinParticipants { get; set; }

    [Display(Name = "Karar zamanı")]
    public int? DecisionHoursBefore { get; set; } = 24;

    /// <summary>Formdaki iki seçenekten veritabanındaki katılım türü.</summary>
    public ParticipationType Participation => !RequiresRegistration
        ? ParticipationType.None
        : UnlimitedCapacity ? ParticipationType.Rsvp : ParticipationType.Registration;

    /// <summary>İngilizce metinler (sitede EN seçilince; boşsa Türkçesi görünür).</summary>
    public EnglishTextDto English { get; set; } = new();

    public static EventFormModel FromDto(EventEditDto dto) => new()
    {
        English = dto.English ?? new EnglishTextDto(),
        Title = dto.Title,
        Slug = dto.Slug,
        Category = dto.Category,
        Summary = dto.Summary,
        Description = dto.Description,
        StartDate = dto.StartDate,
        EndDate = dto.EndDate,
        Location = dto.Location,
        Price = dto.Price,
        DepositAmount = dto.DepositAmount,
        InstallmentCount = dto.InstallmentCount,
        RequiresRegistration = dto.Participation != ParticipationType.None,
        UnlimitedCapacity = dto.Participation == ParticipationType.Rsvp,
        Capacity = dto.Capacity,
        ImageUrl = dto.ImageUrl,
        ImageContain = dto.ImageContain,
        ImageFocus = dto.ImageFocus,
        MinParticipants = dto.MinParticipants,
        DecisionHoursBefore = dto.DecisionHoursBefore ?? 24
    };

    public EventEditDto ToDto() => new()
    {
        English = English,
        Title = Title,
        Slug = Slug,
        Category = Category,
        Summary = Summary,
        Description = Description,
        StartDate = StartDate ?? default,
        EndDate = EndDate,
        Location = Location,
        Price = Price,
        DepositAmount = DepositAmount,
        InstallmentCount = InstallmentCount,
        Participation = Participation,
        Capacity = Participation == ParticipationType.Registration ? Capacity : null,
        ImageUrl = ImageUrl,
        ImageContain = ImageContain,
        ImageFocus = ImageFocus,
        MinParticipants = Participation == ParticipationType.None ? null : MinParticipants,
        DecisionHoursBefore = Participation == ParticipationType.None || MinParticipants is null ? null : DecisionHoursBefore
    };
}
