namespace KirmiziFil.Entities;

/// <summary>
/// Ziyaretçinin sitedeki formdan gönderdiği blog yazısı. Kişisel veri içerir; yalnızca Blog izni olan panel kullanıcıları görür.
/// Editör yazıyı blog taslağına çevirir, düzenler; yönetici onaylayınca gönderenin adıyla yayınlanır.
/// </summary>
public class BlogSubmission : BaseEntity
{
    public string Name { get; set; } = "";

    public string Email { get; set; } = "";

    public string Title { get; set; } = "";

    /// <summary>Düz metin (HTML değil); paragraflar boş satırla ayrılır.</summary>
    public string Text { get; set; } = "";

    /// <summary>İsteğe bağlı fotoğraf: App_Data altında (herkese açık değil), örn. "blog-gonderi/2026/12/….jpg".</summary>
    public string? PhotoPath { get; set; }

    /// <summary>"en": sitede İngilizce seçiliyken gönderildi (e-postalar İngilizce gider).</summary>
    public string? Language { get; set; }

    public BlogSubmissionStatus Status { get; set; } = BlogSubmissionStatus.New;

    /// <summary>Taslağa çevrildiyse oluşan blog yazısı.</summary>
    public int? BlogPostId { get; set; }

    /// <summary>Panel kullanıcılarının notu; gönderene gösterilmez.</summary>
    public string? AdminNote { get; set; }

    /// <summary>"Yazın yayında" e-postası gönderildiği zaman (bir kez gönderilir).</summary>
    public DateTime? PublishedNoticeSentAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime ConsentGivenAt { get; set; }
}

public enum BlogSubmissionStatus
{
    /// <summary>Henüz açılmadı.</summary>
    New,

    /// <summary>Açıldı, karar verilmedi.</summary>
    Read,

    /// <summary>Blog taslağına çevrildi (düzenleme / onay sürecinde).</summary>
    Converted,

    /// <summary>Yazı yayınlandı.</summary>
    Published,

    /// <summary>Yayınlanmayacak.</summary>
    Rejected
}
