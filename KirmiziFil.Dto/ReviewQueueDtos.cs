using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

/// <summary>Onay bekleyenler listesindeki bir satır.</summary>
public class ReviewQueueItemDto
{
    public ShareTarget Target { get; set; }
    public int Id { get; set; }

    /// <summary>true: içeriğin kendisi değil, paylaşım paketi onay bekliyor.</summary>
    public bool IsShare { get; set; }

    public bool IsCourse { get; set; }

    /// <summary>Panel adresindeki tür: "blog", "atolyeler", "kurslar", "etkinlikler".</summary>
    public string AdminSlug => ActivityKinds.AdminSlug(Target, IsCourse);

    public string Title { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string? SubmittedBy { get; set; }
    public DateTime? SubmittedAt { get; set; }
}

public record ReviewFact(string Label, string Value);

/// <summary>Onay için içerik önizlemesi.</summary>
public class ReviewPreviewDto
{
    public ShareTarget Target { get; set; }
    public bool IsCourse { get; set; }
    public string AdminSlug => ActivityKinds.AdminSlug(Target, IsCourse);
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Label { get; set; } = "";
    public string Summary { get; set; } = "";
    public string? ImageUrl { get; set; }
    public bool ImageContain { get; set; }
    public string? ImageFocus { get; set; }

    /// <summary>Tarih, yer, ücret gibi kısa bilgiler.</summary>
    public List<ReviewFact> Facts { get; set; } = new();

    /// <summary>Blogda temizlenmiş HTML; atölye ve etkinlikte null (BodyParagraphs kullanılır).</summary>
    public string? BodyHtml { get; set; }

    public List<string> BodyParagraphs { get; set; } = new();

    public ContentState State { get; set; }
    public string? ReviewNote { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? SubmittedAt { get; set; }

    /// <summary>Paylaşım paketi de onay bekliyor mu?</summary>
    public bool SharePending { get; set; }
}
