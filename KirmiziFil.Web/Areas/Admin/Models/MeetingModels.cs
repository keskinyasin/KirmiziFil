using System.ComponentModel.DataAnnotations;
using System.Globalization;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class MeetingFormModel
{
    public MeetingKind Kind { get; set; } = MeetingKind.Team;

    [StringLength(150, ErrorMessage = "Başlık en fazla 150 karakter olabilir.")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Tarih ve saati seç.")]
    public DateTime? StartsAt { get; set; }

    public DateTime? EndsAt { get; set; }

    [StringLength(150)]
    public string? Location { get; set; }

    [StringLength(150)]
    public string? Organization { get; set; }

    public string? ActivityKey { get; set; }

    public string? Agenda { get; set; }

    public string? Notes { get; set; }

    public List<MeetingParticipantRow> Participants { get; set; } = new();

    public List<MeetingDecisionRow> Decisions { get; set; } = new();

    public MeetingEditDto ToDto() => new()
    {
        Kind = Kind,
        Title = Title ?? "",
        StartsAt = StartsAt ?? default,
        EndsAt = EndsAt,
        Location = Location,
        Organization = Organization,
        ActivityKey = ActivityKey,
        Agenda = Agenda,
        Notes = Notes,
        Participants = Participants.Select(p => p.ToDto()).ToList(),
        Decisions = Decisions.Select(d => new MeetingDecisionDto
        {
            Id = d.Id,
            Text = d.Text ?? "",
            Owner = d.Owner,
            DueDate = d.DueDate,
            Status = d.Status,
            StatusNote = d.StatusNote
        }).ToList()
    };

    public static MeetingFormModel FromDto(MeetingDto m) => new()
    {
        Kind = m.Kind,
        Title = m.Title,
        StartsAt = m.StartsAt,
        EndsAt = m.EndsAt,
        Location = m.Location,
        Organization = m.Organization,
        ActivityKey = m.ActivityKey,
        Agenda = m.Agenda,
        Notes = m.Notes,
        Participants = m.Participants.Select(MeetingParticipantRow.FromDto).ToList(),
        Decisions = m.Decisions.Select(d => new MeetingDecisionRow
        {
            Id = d.Id,
            Text = d.Text,
            Owner = d.Owner,
            DueDate = d.DueDate,
            Status = d.Status,
            StatusNote = d.StatusNote
        }).ToList()
    };

    /// <summary>Yeni not: şablondaki tür, başlık, yer, gündem, not iskeleti ve katılımcılar.</summary>
    public void ApplyTemplate(MeetingTemplateDto t)
    {
        Kind = t.Kind;
        Title = string.IsNullOrWhiteSpace(t.Title) ? Title : t.Title;
        Location = string.IsNullOrWhiteSpace(t.Location) ? Location : t.Location;
        Agenda = t.Agenda;
        Notes = t.NotesOutline;

        foreach (var p in t.Participants.Where(p => Participants.All(x => !Same(x, p))))
        {
            Participants.Add(MeetingParticipantRow.FromDto(p));
        }
    }

    private static bool Same(MeetingParticipantRow row, MeetingParticipantDto p) =>
        (row.UserId is not null && row.UserId == p.UserId) || string.Equals(row.Name, p.Name, StringComparison.CurrentCultureIgnoreCase);

    /// <summary>datetime-local alanı için.</summary>
    public static string Local(DateTime? value) => value?.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture) ?? "";

    public static string DateValue(DateTime? value) => value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
}

public class MeetingParticipantRow
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Role { get; set; }
    public int? UserId { get; set; }
    public bool IsPresent { get; set; } = true;

    public MeetingParticipantDto ToDto() => new()
    {
        Name = Name ?? "",
        Email = Email,
        Role = Role,
        UserId = UserId,
        IsPresent = IsPresent
    };

    public static MeetingParticipantRow FromDto(MeetingParticipantDto p) => new()
    {
        Name = p.Name,
        Email = p.Email,
        Role = p.Role,
        UserId = p.UserId,
        IsPresent = p.IsPresent
    };
}

public class MeetingDecisionRow
{
    public int? Id { get; set; }
    public string? Text { get; set; }
    public string? Owner { get; set; }
    public DateTime? DueDate { get; set; }
    public DecisionStatus Status { get; set; }
    public string? StatusNote { get; set; }
}

public class MeetingTemplateFormModel
{
    [Required(ErrorMessage = "Şablona bir ad ver.")]
    [StringLength(100)]
    public string? Name { get; set; }

    public MeetingKind Kind { get; set; } = MeetingKind.Team;

    [StringLength(150)]
    public string? Title { get; set; }

    [StringLength(150)]
    public string? Location { get; set; }

    public string? Agenda { get; set; }

    public string? NotesOutline { get; set; }

    public List<MeetingParticipantRow> Participants { get; set; } = new();

    public MeetingTemplateDto ToDto() => new()
    {
        Name = Name ?? "",
        Kind = Kind,
        Title = Title,
        Location = Location,
        Agenda = Agenda,
        NotesOutline = NotesOutline,
        Participants = Participants.Select(p => p.ToDto()).ToList()
    };

    public static MeetingTemplateFormModel FromDto(MeetingTemplateDto t) => new()
    {
        Name = t.Name,
        Kind = t.Kind,
        Title = t.Title,
        Location = t.Location,
        Agenda = t.Agenda,
        NotesOutline = t.NotesOutline,
        Participants = t.Participants.Select(MeetingParticipantRow.FromDto).ToList()
    };
}

public class MeetingTemplateEditViewModel
{
    public int? Id { get; set; }

    public MeetingTemplateFormModel Form { get; set; } = new();

    public List<PanelPersonDto> People { get; set; } = new();
}

public class MeetingEditViewModel
{
    public int? Id { get; set; }

    public MeetingFormModel Form { get; set; } = new();

    public List<MeetingActivityOptionDto> Activities { get; set; } = new();

    public List<PanelPersonDto> People { get; set; } = new();

    public List<MeetingTemplateDto> Templates { get; set; } = new();

    /// <summary>Formun şablondan doldurulduğu şablon.</summary>
    public int? TemplateId { get; set; }
}

public class MeetingIndexViewModel
{
    public PagedResultDto<MeetingListItemDto> Page { get; set; } = new();

    public MeetingKind? Kind { get; set; }

    public int? Year { get; set; }

    public List<int> Years { get; set; } = new();

    public string? Search { get; set; }

    /// <summary>Durumu belli olmayan kararlar (ilk birkaçı).</summary>
    public List<MeetingDecisionDto> Unclear { get; set; } = new();

    public int UnclearTotal { get; set; }

    public List<MeetingTemplateDto> Templates { get; set; } = new();

    public string Url(MeetingKind? kind = null, bool clearKind = false, int? page = null)
    {
        var query = new List<string>();
        var k = clearKind ? null : kind ?? Kind;

        if (Year is int y) query.Add("yil=" + y);
        if (k is MeetingKind value) query.Add("tur=" + MeetingKinds.Slug(value));
        if (!string.IsNullOrWhiteSpace(Search)) query.Add("q=" + Uri.EscapeDataString(Search));
        if (page is > 1) query.Add("sayfa=" + page);

        return "/admin/toplantilar" + (query.Count > 0 ? "?" + string.Join("&", query) : "");
    }
}

public class MeetingDecisionsViewModel
{
    public PagedResultDto<MeetingDecisionDto> Page { get; set; } = new();

    public string Filter { get; set; } = "belirsiz";

    public int? Year { get; set; }

    public List<int> Years { get; set; } = new();

    public static readonly (string Slug, string Name)[] Filters =
    [
        ("belirsiz", "Durumu belli değil"),
        ("acik", "Açık"),
        ("yapildi", "Yapıldı"),
        ("yapilmadi", "Yapılmadı"),
        ("tumu", "Tümü")
    ];

    public static DecisionFilter Parse(string? slug) => slug switch
    {
        "acik" => DecisionFilter.Open,
        "yapildi" => DecisionFilter.Done,
        "yapilmadi" => DecisionFilter.NotDone,
        "tumu" => DecisionFilter.All,
        _ => DecisionFilter.Unclear
    };

    public string Url(string? filter = null, int? page = null)
    {
        var query = new List<string> { "durum=" + (filter ?? Filter) };
        if (Year is int y) query.Add("yil=" + y);
        if (page is > 1) query.Add("sayfa=" + page);
        return "/admin/toplantilar/kararlar?" + string.Join("&", query);
    }
}

public class MeetingDetailViewModel
{
    public MeetingDto Meeting { get; set; } = new();

    /// <summary>Panelde bu notun tam adresi.</summary>
    public string PanelUrl { get; set; } = "";

    public string WhatsAppText => MeetingText.Build(Meeting, whatsapp: true);

    public string PlainText => MeetingText.Build(Meeting, whatsapp: false);

    public string WhatsAppUrl => "https://wa.me/?text=" + Uri.EscapeDataString(WhatsAppText);

    public string MailtoUrl => "mailto:?subject=" + Uri.EscapeDataString($"{Meeting.KindName}: {Meeting.Title}")
                               + "&body=" + Uri.EscapeDataString(PlainText);
}

/// <summary>Not ve şablon formlarındaki katılımcı satırları.</summary>
public sealed record MeetingParticipantsEditor(List<MeetingParticipantRow> Rows, List<PanelPersonDto> People, bool ShowPresence);

/// <summary>Karar durumunu değiştirme düğmeleri; Back: işlemden sonra dönülecek adres.</summary>
public sealed record MeetingDecisionStatusForm(MeetingDecisionDto Decision, string Back);
