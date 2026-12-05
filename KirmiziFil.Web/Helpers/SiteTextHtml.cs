using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;

namespace KirmiziFil.Web.Helpers;

/// <summary>
/// Admin panelinden gelen düz metni güvenli HTML'e çevirir: her şey encode edilir,
/// yalnızca <c>[metin](/adres)</c> yazımı bağlantıya dönüşür.
/// </summary>
public static partial class SiteTextHtml
{
    [GeneratedRegex(@"\[([^\]\n]+)\]\(((?:/|https?://|mailto:)[^\s)]*)\)")]
    private static partial Regex LinkPattern();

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

        return new HtmlString(html);
    }
}
