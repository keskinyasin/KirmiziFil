namespace KirmiziFil.Web.ViewModels;

/// <summary>Kapak görseli: kartlarda sabit oranlı çerçeve, detayda kendi oranında gösterilir.</summary>
public class CoverImageViewModel
{
    public string Url { get; set; } = "";

    /// <summary>true: "Tam sığdır" (boşluk bulanık arka planla dolar), false: "Doldur".</summary>
    public bool Contain { get; set; }

    /// <summary>"Doldur"da odak noktası (CSS object-position), örn. "50% 30%".</summary>
    public string Position { get; set; } = "50% 50%";

    public string Alt { get; set; } = "";

    /// <summary>Görsel yoksa null döner.</summary>
    public static CoverImageViewModel? From(string? url, bool contain, string? focus, string alt = "")
    {
        return string.IsNullOrWhiteSpace(url)
            ? null
            : new CoverImageViewModel
            {
                Url = url,
                Contain = contain,
                Position = string.IsNullOrWhiteSpace(focus) ? "50% 50%" : focus,
                Alt = alt
            };
    }
}
