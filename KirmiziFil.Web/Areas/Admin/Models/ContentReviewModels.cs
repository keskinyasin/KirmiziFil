using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

/// <summary>Atölye/etkinlik düzenleme ekranındaki onay uyarıları, inceleme kutusu ve yayın düğmeleri.</summary>
public class ReviewPanelViewModel
{
    public ContentState State { get; set; } = ContentState.Draft;
    public bool IsAdmin { get; set; }
    public bool IsNew { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime? SubmittedAt { get; set; }

    /// <summary>Yöneticinin "düzeltme iste" derken yazdığı not (hata sonrası formu korumak için).</summary>
    public string? NewReviewNote { get; set; }

    /// <summary>"atölye", "etkinlik"…</summary>
    public string Noun { get; set; } = "içerik";

    public bool IsPending => State == ContentState.PendingReview;
    public bool IsLive => State is ContentState.Published or ContentState.Scheduled;
}

/// <summary>Kapak görseli seçici (atölye, etkinlik).</summary>
public class CoverPickerViewModel
{
    /// <summary>Form alanlarının ön eki (Form.ImageUrl, Form.ImageContain, Form.ImageFocus).</summary>
    public string Prefix { get; set; } = "Form";
    public string? Value { get; set; }
    public bool Contain { get; set; }
    public string? Focus { get; set; }

    /// <summary>uploads altındaki klasör: "atolye", "etkinlik"</summary>
    public string Folder { get; set; } = "";

    public string UploadUrl { get; set; } = "/admin/gorsel";
}

/// <summary>Kategori seçimi: mevcut kategoriler + "Diğer…" (yeni kategori adı yazılır).</summary>
public class CategorySelectViewModel
{
    public IReadOnlyList<string> Options { get; set; } = Array.Empty<string>();
    public string? Value { get; set; }
    public string FieldName { get; set; } = "Form.Category";
    public string FieldId { get; set; } = "Form_Category";
    public int MaxLength { get; set; } = 60;
    public string? Hint { get; set; }
    public string? Error { get; set; }
}

/// <summary>Asgari katılımcı alanları (atölye, etkinlik).</summary>
public class MinimumRuleViewModel
{
    public int? MinParticipants { get; set; }
    public int? DecisionHoursBefore { get; set; }
    public string? Error { get; set; }

    public static readonly (int Hours, string Label)[] HourOptions =
    {
        (6, "Başlamadan 6 saat önce"),
        (12, "Başlamadan 12 saat önce"),
        (24, "Başlamadan 1 gün önce"),
        (48, "Başlamadan 2 gün önce"),
        (72, "Başlamadan 3 gün önce"),
        (168, "Başlamadan 1 hafta önce")
    };
}

public static class ContentStateTabs
{
    /// <summary>Atölye/etkinlik listelerindeki sekmeler (zamanlama yalnızca blogda).</summary>
    public static readonly ContentState[] Basic =
    {
        ContentState.PendingReview, ContentState.ChangesRequested, ContentState.Draft, ContentState.Published
    };
}
