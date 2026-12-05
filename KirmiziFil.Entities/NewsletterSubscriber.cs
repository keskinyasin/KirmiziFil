namespace KirmiziFil.Entities;

/// <summary>Bülten (etkinlik ve yeni yazı duyuruları) abonesi.</summary>
public class NewsletterSubscriber : BaseEntity
{
    public string Email { get; set; } = "";

    /// <summary>Aboneliğin geldiği yer: "blog", "mobil-davet"…</summary>
    public string? Source { get; set; }

    public DateTime ConsentGivenAt { get; set; }
}
