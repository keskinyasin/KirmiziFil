using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class WorkshopListViewModel
{
    public IReadOnlyList<WorkshopAdminListItemDto> AllItems { get; set; } = Array.Empty<WorkshopAdminListItemDto>();
    public IReadOnlyList<WorkshopAdminListItemDto> Items { get; set; } = Array.Empty<WorkshopAdminListItemDto>();
    public ContentState? Filter { get; set; }

    public int CountOf(ContentState state) => AllItems.Count(i => i.State == state);
}

public class WorkshopEditViewModel
{
    public int? Id { get; set; }
    public WorkshopFormModel Form { get; set; } = new();
    public ReviewPanelViewModel Review { get; set; } = new();
    public string? LiveUrl { get; set; }
    public int Confirmed { get; set; }
    public int Waitlisted { get; set; }
}

public class WorkshopFormModel
{
    [Display(Name = "Atölye adı")]
    [Required(ErrorMessage = "Atölyenin adını yaz.")]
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
    [Required(ErrorMessage = "Atölyeyi anlatan bir açıklama yaz.")]
    [StringLength(6000, ErrorMessage = "En fazla {1} karakter.")]
    public string Description { get; set; } = "";

    [Display(Name = "Kolaylaştırıcı")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter.")]
    public string? Instructor { get; set; }

    [Display(Name = "Yer")]
    [StringLength(200, ErrorMessage = "En fazla {1} karakter.")]
    public string? Location { get; set; }

    [Display(Name = "Ücret (₺)")]
    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 arasında olmalı (ücretsizse 0).")]
    public decimal Price { get; set; }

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

    public List<SessionFormModel> Sessions { get; set; } = new();

    public static WorkshopFormModel FromDto(WorkshopEditDto dto) => new()
    {
        Title = dto.Title,
        Slug = dto.Slug,
        Summary = dto.Summary,
        Description = dto.Description,
        Instructor = dto.Instructor,
        Location = dto.Location,
        Price = dto.Price,
        Capacity = dto.Capacity,
        UnlimitedCapacity = dto.Capacity is null,
        ImageUrl = dto.ImageUrl,
        ImageContain = dto.ImageContain,
        ImageFocus = dto.ImageFocus,
        MinParticipants = dto.MinParticipants,
        DecisionHoursBefore = dto.DecisionHoursBefore ?? 24,
        Sessions = dto.Sessions.Select(s => new SessionFormModel { StartDate = s.StartDate, EndDate = s.EndDate }).ToList()
    };

    public WorkshopEditDto ToDto() => new()
    {
        Title = Title,
        Slug = Slug,
        Summary = Summary,
        Description = Description,
        Instructor = Instructor,
        Location = Location,
        Price = Price,
        Capacity = UnlimitedCapacity ? null : Capacity,
        ImageUrl = ImageUrl,
        ImageContain = ImageContain,
        ImageFocus = ImageFocus,
        MinParticipants = MinParticipants,
        DecisionHoursBefore = MinParticipants is null ? null : DecisionHoursBefore,
        Sessions = Sessions
            .Where(s => s.StartDate is not null)
            .Select(s => new WorkshopSessionDto
            {
                StartDate = s.StartDate!.Value,
                EndDate = s.EndDate ?? s.StartDate!.Value
            })
            .ToList()
    };
}

public class SessionFormModel
{
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}
