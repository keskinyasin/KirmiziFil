using System.Globalization;
using System.Text.RegularExpressions;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Content;

/// <summary>Kapak görseli ayarlarını (adres, doldur/tam sığdır, odak noktası) doğrulayıp uygular.</summary>
public static partial class CoverImage
{
    [GeneratedRegex(@"^\s*(\d{1,3}(?:\.\d+)?)%\s+(\d{1,3}(?:\.\d+)?)%\s*$")]
    private static partial Regex FocusPattern();

    public static void Apply(IHasCoverImage target, string? imageUrl, bool contain, string? focus)
    {
        target.ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        target.ImageContain = target.ImageUrl is not null && contain;
        target.ImageFocus = target.ImageUrl is null ? null : NormalizeFocus(focus);
    }

    /// <summary>"x% y%" biçimine getirir (0–100 arası, tam sayı); geçersizse ya da ortadaysa null.</summary>
    public static string? NormalizeFocus(string? focus)
    {
        if (string.IsNullOrWhiteSpace(focus))
        {
            return null;
        }

        var match = FocusPattern().Match(focus);

        if (!match.Success)
        {
            return null;
        }

        var x = Clamp(match.Groups[1].Value);
        var y = Clamp(match.Groups[2].Value);

        return x == 50 && y == 50 ? null : $"{x}% {y}%";
    }

    private static int Clamp(string value)
    {
        var number = double.Parse(value, CultureInfo.InvariantCulture);
        return (int)Math.Round(Math.Clamp(number, 0, 100));
    }
}
