using System.Globalization;
using System.Text;
using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

public static class MeetingKinds
{
    public static readonly MeetingKind[] All = [MeetingKind.Team, MeetingKind.ActivityReport, MeetingKind.External];

    public static string Name(MeetingKind kind) => kind switch
    {
        MeetingKind.ActivityReport => "Etkinlik raporu",
        MeetingKind.External => "Dış toplantı",
        _ => "Ekip toplantısı"
    };

    /// <summary>Kısa ad (filtre düğmeleri).</summary>
    public static string ShortName(MeetingKind kind) => kind switch
    {
        MeetingKind.ActivityReport => "Raporlar",
        MeetingKind.External => "Dış toplantılar",
        _ => "Ekip"
    };

    public static string Slug(MeetingKind kind) => kind switch
    {
        MeetingKind.ActivityReport => "rapor",
        MeetingKind.External => "dis",
        _ => "ekip"
    };

    public static MeetingKind? FromSlug(string? slug) => All.Cast<MeetingKind?>().FirstOrDefault(k => Slug(k!.Value) == slug);

    /// <summary>Her satırı bir madde olarak böler (boş satırlar ve baştaki "-", "•", "1." atılır).</summary>
    public static List<string> Lines(string? text) => (text ?? "")
        .Split('\n')
        .Select(l => l.Trim().TrimStart('-', '•', '*', '–').Trim())
        .Select(l => System.Text.RegularExpressions.Regex.Replace(l, @"^\d+[.)]\s*", ""))
        .Where(l => l.Length > 0)
        .ToList();
}

public class MeetingParticipantDto
{
    public string Name { get; set; } = "";
    public string? Email { get; set; }
    public string? Role { get; set; }
    public int? UserId { get; set; }
    public bool IsPresent { get; set; } = true;
}

/// <summary>Karar durumlarının adları.</summary>
public static class DecisionStatuses
{
    public static readonly DecisionStatus[] All = [DecisionStatus.Pending, DecisionStatus.InProgress, DecisionStatus.Done, DecisionStatus.NotDone];

    public static string Name(DecisionStatus status) => status switch
    {
        DecisionStatus.InProgress => "Sürüyor",
        DecisionStatus.Done => "Yapıldı",
        DecisionStatus.NotDone => "Yapılmadı",
        _ => "Bekliyor"
    };

    public static string Slug(DecisionStatus status) => status switch
    {
        DecisionStatus.InProgress => "suruyor",
        DecisionStatus.Done => "yapildi",
        DecisionStatus.NotDone => "yapilmadi",
        _ => "bekliyor"
    };

    /// <summary>Tarihsiz bir karar, toplantının üzerinden bu kadar gün geçince "durumu belli değil" sayılır.</summary>
    public const int UnclearAfterDays = 14;

    public static DateTime UnclearBefore => DateTime.Today.AddDays(-UnclearAfterDays);

    public static bool IsOpen(DecisionStatus status) => status is DecisionStatus.Pending or DecisionStatus.InProgress;

    /// <summary>Son tarihi geçmiş açık karar ya da tarihsiz ve eski toplantıda hâlâ "Bekliyor".</summary>
    public static bool IsUnclear(DecisionStatus status, DateTime? dueDate, DateTime meetingDate) =>
        IsOpen(status) && (dueDate is DateTime d ? d.Date < DateTime.Today : status == DecisionStatus.Pending && meetingDate < UnclearBefore);
}

public class MeetingDecisionDto
{
    public int? Id { get; set; }
    public string Text { get; set; } = "";
    public string? Owner { get; set; }
    public DateTime? DueDate { get; set; }
    public DecisionStatus Status { get; set; }
    public string? StatusNote { get; set; }
    public DateTime? StatusChangedAt { get; set; }

    // Kararlar listesi için
    public int MeetingId { get; set; }
    public string? MeetingTitle { get; set; }
    public DateTime MeetingDate { get; set; }

    public string StatusName => DecisionStatuses.Name(Status);
    public string StatusSlug => DecisionStatuses.Slug(Status);
    public bool IsOpen => DecisionStatuses.IsOpen(Status);
    public bool IsUnclear => DecisionStatuses.IsUnclear(Status, DueDate, MeetingDate);
    public bool IsOverdue => IsOpen && DueDate is DateTime d && d.Date < DateTime.Today;
}

public class MeetingListItemDto
{
    public int Id { get; set; }
    public MeetingKind Kind { get; set; }
    public string Title { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public string? Location { get; set; }
    public string? Organization { get; set; }
    public int PresentCount { get; set; }
    public int DecisionCount { get; set; }
    public int DoneCount { get; set; }
    public int UnclearCount { get; set; }
    public string KindName => MeetingKinds.Name(Kind);
    public string KindSlug => MeetingKinds.Slug(Kind);
}

public class MeetingDto
{
    public int Id { get; set; }
    public MeetingKind Kind { get; set; }
    public string Title { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public string? Location { get; set; }
    public string? Organization { get; set; }

    /// <summary>"w-12" (atölye/kurs) ya da "e-5" (etkinlik).</summary>
    public string? ActivityKey { get; set; }
    public string? ActivityTitle { get; set; }
    public string? ActivityAdminPath { get; set; }
    public int? RegisteredCount { get; set; }
    public int? AttendedCount { get; set; }

    public string? Agenda { get; set; }
    public string? Notes { get; set; }

    public List<MeetingParticipantDto> Participants { get; set; } = new();
    public List<MeetingDecisionDto> Decisions { get; set; } = new();

    public DateTime UpdatedAt { get; set; }
    public DateTime? EmailedAt { get; set; }

    public string KindName => MeetingKinds.Name(Kind);
    public string KindSlug => MeetingKinds.Slug(Kind);
    public List<string> AgendaItems => MeetingKinds.Lines(Agenda);
    public int DoneCount => Decisions.Count(d => d.Status == DecisionStatus.Done);
    public int UnclearCount => Decisions.Count(d => d.IsUnclear);
    public List<MeetingParticipantDto> Present => Participants.Where(p => p.IsPresent).ToList();
    public List<MeetingParticipantDto> Absent => Participants.Where(p => !p.IsPresent).ToList();
    public int EmailCount => Participants.Count(p => !string.IsNullOrWhiteSpace(p.Email));
}

public class MeetingEditDto
{
    public MeetingKind Kind { get; set; }
    public string Title { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public string? Location { get; set; }
    public string? Organization { get; set; }
    public string? ActivityKey { get; set; }
    public string? Agenda { get; set; }
    public string? Notes { get; set; }
    public List<MeetingParticipantDto> Participants { get; set; } = new();
    public List<MeetingDecisionDto> Decisions { get; set; } = new();
}

/// <summary>Toplantı şablonu: aynı düzende not tutmak için.</summary>
public class MeetingTemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public MeetingKind Kind { get; set; }
    public string? Title { get; set; }
    public string? Location { get; set; }
    public string? Agenda { get; set; }
    public string? NotesOutline { get; set; }
    public List<MeetingParticipantDto> Participants { get; set; } = new();
    public string KindName => MeetingKinds.Name(Kind);
}

/// <summary>Rapor için seçilebilecek atölye/kurs/etkinlik.</summary>
public sealed record MeetingActivityOptionDto(string Key, string Title, DateTime Start, string KindName);

/// <summary>Katılımcı olarak eklenebilecek panel kullanıcısı.</summary>
public sealed record PanelPersonDto(int UserId, string Name, string? Email);

/// <summary>Yeni rapor formunu doldurmak için seçilen etkinliğin bilgileri.</summary>
public sealed record MeetingActivityInfoDto(string Key, string Title, DateTime? Start, string? Location);

/// <summary>WhatsApp / e-posta için düz metin özet.</summary>
public static class MeetingText
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    public static string When(MeetingDto m)
    {
        var text = m.StartsAt.ToString("d MMMM yyyy, dddd HH:mm", Turkish);

        if (m.EndsAt is DateTime end && end > m.StartsAt)
        {
            text += end.Date == m.StartsAt.Date ? $"–{end:HH\\:mm}" : " – " + end.ToString("d MMMM HH:mm", Turkish);
        }

        return text;
    }

    public static string Person(MeetingParticipantDto p) =>
        string.IsNullOrWhiteSpace(p.Role) ? p.Name : $"{p.Name} ({p.Role})";

    public static string DecisionLine(MeetingDecisionDto d)
    {
        var extra = new List<string>();
        if (!string.IsNullOrWhiteSpace(d.Owner)) extra.Add(d.Owner!);
        if (d.DueDate is DateTime due) extra.Add("son tarih " + due.ToString("d MMMM", Turkish));
        var status = d.Status == DecisionStatus.Pending ? "" : $" [{d.StatusName}]";
        return d.Text + (extra.Count > 0 ? " — " + string.Join(", ", extra) : "") + status;
    }

    /// <param name="whatsapp">true: *kalın* başlıklar (WhatsApp biçimi).</param>
    /// <param name="panelUrl">Sona eklenecek panel bağlantısı (varsa).</param>
    public static string Build(MeetingDto m, bool whatsapp, string? panelUrl = null)
    {
        string B(string s) => whatsapp ? $"*{s}*" : s.ToUpper(Turkish);
        var sb = new StringBuilder();

        sb.AppendLine(whatsapp ? $"*{m.Title}*" : m.Title);
        sb.AppendLine($"{m.KindName} · {When(m)}");

        if (!string.IsNullOrWhiteSpace(m.Location)) sb.AppendLine("📍 " + m.Location);
        if (!string.IsNullOrWhiteSpace(m.Organization)) sb.AppendLine("Görüşülen: " + m.Organization);

        if (m.Kind == MeetingKind.ActivityReport && m.ActivityTitle is not null)
        {
            var counts = m.RegisteredCount is int r ? $"{r} kayıt" : "";
            if (m.AttendedCount is int a) counts += (counts.Length > 0 ? ", " : "") + $"{a} kişi geldi";
            sb.AppendLine($"Etkinlik: {m.ActivityTitle}" + (counts.Length > 0 ? $" ({counts})" : ""));
        }

        if (m.Present.Count > 0)
        {
            sb.AppendLine().AppendLine(B("Katılanlar")).AppendLine(string.Join(", ", m.Present.Select(Person)));
        }

        if (m.Absent.Count > 0)
        {
            sb.AppendLine("Katılamayanlar: " + string.Join(", ", m.Absent.Select(p => p.Name)));
        }

        Section(sb, B("Gündem"), m.AgendaItems, numbered: true);

        if (!string.IsNullOrWhiteSpace(m.Notes))
        {
            sb.AppendLine().AppendLine(B("Notlar")).AppendLine(m.Notes!.Trim());
        }

        Section(sb, B("Kararlar"), m.Decisions.Select(DecisionLine).ToList(), numbered: true);

        if (panelUrl is not null)
        {
            sb.AppendLine().AppendLine("Panelde: " + panelUrl);
        }

        return sb.ToString().TrimEnd().Replace("\r\n", "\n");
    }

    private static void Section(StringBuilder sb, string title, List<string> lines, bool numbered)
    {
        if (lines.Count == 0) return;

        sb.AppendLine().AppendLine(title);

        for (var i = 0; i < lines.Count; i++)
        {
            sb.AppendLine((numbered ? $"{i + 1}. " : "• ") + lines[i]);
        }
    }
}
