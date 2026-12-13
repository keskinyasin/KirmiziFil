using System.Globalization;

namespace KirmiziFil.Business.Localization;

/// <summary>
/// Panelden yazılan içeriklerin (atölye, etkinlik, blog, menü) dili: sitede EN seçiliyse İngilizcesi,
/// İngilizcesi yazılmamışsa Türkçesi. Panel her zaman Türkçe açıldığı için orada hep Türkçe döner.
/// </summary>
public static class ContentLang
{
    public static bool IsEnglish => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en";

    public static string Pick(string turkish, string? english) =>
        IsEnglish && !string.IsNullOrWhiteSpace(english) ? english : turkish;

    public static string? PickOptional(string? turkish, string? english) =>
        IsEnglish && !string.IsNullOrWhiteSpace(english) ? english : turkish;

    /// <summary>EN seçili ama İngilizcesi yazılmamış (sitede "Türkçe" notu gösterilir).</summary>
    public static bool IsMissing(string? english) => IsEnglish && string.IsNullOrWhiteSpace(english);
}
