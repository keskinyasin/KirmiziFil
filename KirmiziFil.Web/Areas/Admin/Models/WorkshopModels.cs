using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class WorkshopListViewModel
{
    public WorkshopKind Kind { get; set; }
    public bool IsCourse => Kind == WorkshopKind.Course;

    public IReadOnlyList<WorkshopAdminListItemDto> AllItems { get; set; } = Array.Empty<WorkshopAdminListItemDto>();
    public IReadOnlyList<WorkshopAdminListItemDto> Items { get; set; } = Array.Empty<WorkshopAdminListItemDto>();
    public ContentState? Filter { get; set; }

    public int CountOf(ContentState state) => AllItems.Count(i => i.State == state);
}

public class WorkshopEditViewModel
{
    public WorkshopKind Kind { get; set; }
    public bool IsCourse => Kind == WorkshopKind.Course;

    /// <summary>Panel adresindeki tür: "atolyeler" ya da "kurslar".</summary>
    public string KindSlug => IsCourse ? "kurslar" : "atolyeler";

    public int? Id { get; set; }
    public WorkshopFormModel Form { get; set; } = new();
    public ReviewPanelViewModel Review { get; set; } = new();
    public string? LiveUrl { get; set; }
    public int Confirmed { get; set; }
    public int Waitlisted { get; set; }

    /// <summary>Aynı saatte başka buluşma varsa uyarı.</summary>
    public ConflictPanelViewModel? Conflicts { get; set; }
}

public class WorkshopFormModel
{
    /// <summary>
    /// Çakışma uyarısında "yine de kaydet" işaretlenen çakışmalar (anahtarları, virgülle).
    /// Tarih değişip yeni bir çakışma çıkarsa yeniden sorulur.
    /// </summary>
    public string? AcknowledgedConflicts { get; set; }

    [Display(Name = "Ad")]
    [Required(ErrorMessage = "Adını yaz.")]
    [StringLength(150, ErrorMessage = "En fazla {1} karakter.")]
    public string Title { get; set; } = "";

    [Display(Name = "Adres")]
    [StringLength(180, ErrorMessage = "En fazla {1} karakter.")]
    public string? Slug { get; set; }

    [Display(Name = "Kısa tanıtım")]
    [Required(ErrorMessage = "Kartlarda görünecek kısa bir tanıtım yaz.")]
    [StringLength(300, ErrorMessage = "En fazla {1} karakter.")]
    public string Summary { get; set; } = "";

    [Display(Name = "Açıklama")]
    [Required(ErrorMessage = "Anlatan bir açıklama yaz.")]
    [StringLength(6000, ErrorMessage = "En fazla {1} karakter.")]
    public string Description { get; set; } = "";

    [Display(Name = "Kolaylaştırıcı")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter.")]
    public string? Instructor { get; set; }

    [Display(Name = "Yer")]
    [StringLength(200, ErrorMessage = "En fazla {1} karakter.")]
    public string? Location { get; set; }

    [Display(Name = "Ücret (TL)")]
    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 arasında olmalı (ücretsizse 0).")]
    public decimal Price { get; set; }

    [Display(Name = "Rezervasyon ücreti (TL)")]
    [Range(0, 100000, ErrorMessage = "Rezervasyon ücreti 0 ile 100.000 arasında olmalı (yoksa boş bırak).")]
    public decimal? DepositAmount { get; set; }

    [Display(Name = "Kontenjan")]
    [Range(1, 1000, ErrorMessage = "Kontenjan 1 ile 1000 arasında olmalı.")]
    public int? Capacity { get; set; } = 12;

    /// <summary>İşaretliyse kontenjan yok; herkesin kaydı onaylanır.</summary>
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

    // ---- Yalnızca kurslarda

    [Display(Name = "Seviye")]
    public CourseLevel? Level { get; set; }

    [Display(Name = "Yaş grubu")]
    [StringLength(60, ErrorMessage = "En fazla {1} karakter.")]
    public string? AgeGroup { get; set; }

    [Display(Name = "Önkoşul / gerekenler")]
    [StringLength(500, ErrorMessage = "En fazla {1} karakter.")]
    public string? Prerequisites { get; set; }

    [Display(Name = "Taksit sayısı")]
    [Range(2, 24, ErrorMessage = "Taksit sayısı 2 ile 24 arasında olmalı (taksit yoksa boş bırak).")]
    public int? InstallmentCount { get; set; }

    [Display(Name = "Ücret notu")]
    [StringLength(200, ErrorMessage = "En fazla {1} karakter.")]
    public string? PricingNote { get; set; }

    [Display(Name = "Katılım sertifikası verilsin")]
    public bool CertificateEnabled { get; set; }

    [Display(Name = "En az devam (%)")]
    [Range(1, 100, ErrorMessage = "Devam oranı 1 ile 100 arasında olmalı.")]
    public int? CertificateMinAttendance { get; set; } = 80;

    public List<SessionFormModel> Sessions { get; set; } = new();

    /// <summary>İngilizce metinler (sitede EN seçilince; boşsa Türkçesi görünür).</summary>
    public EnglishTextDto English { get; set; } = new();

    public static WorkshopFormModel FromDto(WorkshopEditDto dto) => new()
    {
        English = dto.English ?? new EnglishTextDto(),
        Title = dto.Title,
        Slug = dto.Slug,
        Summary = dto.Summary,
        Description = dto.Description,
        Instructor = dto.Instructor,
        Location = dto.Location,
        Price = dto.Price,
        DepositAmount = dto.DepositAmount,
        Capacity = dto.Capacity,
        UnlimitedCapacity = dto.Capacity is null,
        ImageUrl = dto.ImageUrl,
        ImageContain = dto.ImageContain,
        ImageFocus = dto.ImageFocus,
        MinParticipants = dto.MinParticipants,
        DecisionHoursBefore = dto.DecisionHoursBefore ?? 24,
        Level = dto.Level,
        AgeGroup = dto.AgeGroup,
        Prerequisites = dto.Prerequisites,
        InstallmentCount = dto.InstallmentCount,
        PricingNote = dto.PricingNote,
        CertificateEnabled = dto.CertificateEnabled,
        CertificateMinAttendance = dto.CertificateMinAttendance ?? 80,
        Sessions = dto.Sessions
            .Select(s => new SessionFormModel { Id = s.Id, StartDate = s.StartDate, EndDate = s.EndDate, Topic = s.Topic, TopicEn = s.TopicEn })
            .ToList()
    };

    public WorkshopEditDto ToDto() => new()
    {
        English = English,
        Title = Title,
        Slug = Slug,
        Summary = Summary,
        Description = Description,
        Instructor = Instructor,
        Location = Location,
        Price = Price,
        DepositAmount = DepositAmount,
        Capacity = UnlimitedCapacity ? null : Capacity,
        ImageUrl = ImageUrl,
        ImageContain = ImageContain,
        ImageFocus = ImageFocus,
        MinParticipants = MinParticipants,
        DecisionHoursBefore = MinParticipants is null ? null : DecisionHoursBefore,
        Level = Level,
        AgeGroup = AgeGroup,
        Prerequisites = Prerequisites,
        InstallmentCount = InstallmentCount,
        PricingNote = PricingNote,
        CertificateEnabled = CertificateEnabled,
        CertificateMinAttendance = CertificateEnabled ? CertificateMinAttendance : null,
        Sessions = Sessions
            .Where(s => s.StartDate is not null)
            .Select(s => new WorkshopSessionDto
            {
                Id = s.Id,
                StartDate = s.StartDate!.Value,
                EndDate = s.EndDate ?? s.StartDate!.Value,
                Topic = s.Topic,
                TopicEn = s.TopicEn
            })
            .ToList()
    };
}

public class SessionFormModel
{
    /// <summary>Kayıtlı oturumun Id'si (yeni eklenende boş).</summary>
    public int? Id { get; set; }

    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    /// <summary>Kurslarda dersin konusu.</summary>
    [StringLength(200, ErrorMessage = "Ders konusu en fazla {1} karakter.")]
    public string? Topic { get; set; }

    /// <summary>Ders konusunun İngilizcesi.</summary>
    [StringLength(200, ErrorMessage = "Ders konusu en fazla {1} karakter.")]
    public string? TopicEn { get; set; }
}
