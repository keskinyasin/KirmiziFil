namespace KirmiziFil.Dto;

/// <summary>Tarayıcıdan gelen sayfa görüntüleme bildirimi + isteğin kendisinden okunan bilgiler.</summary>
public class PageViewTrackDto
{
    public string? Path { get; set; }
    public string? Referrer { get; set; }

    /// <summary>Adresteki utm_source (örn. Instagram paylaşımına eklenmiş).</summary>
    public string? UtmSource { get; set; }

    public string? UserAgent { get; set; }
    public string? IpAddress { get; set; }

    /// <summary>Sitenin kendi alan adı; site içi geçişleri ayırmak için.</summary>
    public string? Host { get; set; }
}

public class ClickTrackDto
{
    public string? Name { get; set; }
    public string? Path { get; set; }
    public string? UserAgent { get; set; }
    public string? IpAddress { get; set; }
}
