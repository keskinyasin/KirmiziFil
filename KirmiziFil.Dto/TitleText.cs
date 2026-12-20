using System.Text.RegularExpressions;

namespace KirmiziFil.Dto;

/// <summary>
/// Başlıkta satır başı: panelde başlık kutusunda Enter'a basılan yerden sitede ve paylaşım görselinde alt satıra geçilir.
/// Title her zaman tek satırdır (e-posta, takvim, arama, adres…); satırlı hali ayrıca DisplayTitle'da tutulur.
/// </summary>
public static partial class TitleText
{
    [GeneratedRegex(@"\s*\r?\n\s*")]
    private static partial Regex LineBreak();

    /// <summary>Tek satır: satır başları boşluk olur.</summary>
    public static string SingleLine(string? title) => LineBreak().Replace((title ?? "").Trim(), " ");

    /// <summary>Satır başı varsa satırlı hali ("…:\n4 Haftalık…"), yoksa null.</summary>
    public static string? Display(string? title)
    {
        var lines = (title ?? "").Replace("\r\n", "\n").Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)
            .ToList();

        return lines.Count > 1 ? string.Join("\n", lines) : null;
    }
}
