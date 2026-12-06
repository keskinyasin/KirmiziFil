namespace KirmiziFil.Entities;

/// <summary>Kapak görseli olan içerik: görselin adresi ve kartlardaki yerleşimi.</summary>
public interface IHasCoverImage
{
    string? ImageUrl { get; set; }

    /// <summary>
    /// true: "Tam sığdır" (görselin tamamı görünür, boşluk bulanık arka planla dolar).
    /// false: "Doldur" (alan tamamen kaplanır, taşan kısım kırpılır).
    /// </summary>
    bool ImageContain { get; set; }

    /// <summary>"Doldur"da görünecek bölümün odak noktası, örn. "50% 30%". Boşsa ortası.</summary>
    string? ImageFocus { get; set; }
}
