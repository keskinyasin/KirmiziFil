namespace KirmiziFil.Dto;

/// <summary>Yazı detay sayfası için: temizlenmiş HTML içerik ve okuma süresi.</summary>
public class BlogPostDetailDto : BlogPostDto
{
    /// <summary>Yalnızca izin verilen biçimleri içeren, güvenli HTML.</summary>
    public string ContentHtml { get; set; } = "";

    public int ReadingMinutes { get; set; }
}
