using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;

namespace KirmiziFil.Web.Helpers;

/// <summary>
/// Admin panelinden gelen düz metni güvenli HTML'e çevirir: her şey encode edilir;
/// yalnızca <c>[metin](/adres)</c> bağlantıya, <c>**metin**</c> kalına, <c>*metin*</c> italiğe dönüşür.
/// </summary>
public static partial class SiteTextHtml
{
    [GeneratedRegex(@"\[([^\]\n]+)\]\(((?:/|https?://|mailto:)[^\s)]*)\)")]
    private static partial Regex LinkPattern();

    [GeneratedRegex(@"\*\*(?=\S)(.+?)(?<=\S)\*\*(?!\*)")]
    private static partial Regex BoldPattern();

    [GeneratedRegex(@"(?<![*\w])\*(?=[^\s*])([^*\n]+?)(?<=\S)\*(?![*\w])")]
    private static partial Regex ItalicPattern();

    /// <summary>Biçim işaretlerini atar; meta açıklama gibi düz metin gereken yerler için.</summary>
    public static string Plain(string? text)
    {
        if (string.IsNullOrEmpty(text)) return text ?? "";

        var plain = LinkPattern().Replace(text, m => m.Groups[1].Value);
        plain = BoldPattern().Replace(plain, m => m.Groups[1].Value);
        return ItalicPattern().Replace(plain, m => m.Groups[1].Value);
    }

    public static IHtmlContent Format(string text)
    {
        var encoded = HtmlEncoder.Default.Encode(text);

        var html = LinkPattern().Replace(encoded, match =>
        {
            var label = match.Groups[1].Value;
            var url = match.Groups[2].Value;
            var external = url.StartsWith("http", StringComparison.OrdinalIgnoreCase);

            return external
                ? $"<a href=\"{url}\" target=\"_blank\" rel=\"noopener\">{label}</a>"
                : $"<a href=\"{url}\">{label}</a>";
        });

        html = BoldPattern().Replace(html, m => $"<strong>{m.Groups[1].Value}</strong>");
        html = ItalicPattern().Replace(html, m => $"<em>{m.Groups[1].Value}</em>");

        return new HtmlString(html);
    }
}
