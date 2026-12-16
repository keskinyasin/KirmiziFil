using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;

namespace KirmiziFil.Web.Helpers;

/// <summary>
/// Panelden düzenlenen uzun metinler (manifesto, taahhütname, yasal metinler) için basit biçim:
/// boş satır paragraf ayırır; "## " ile başlayan satır ara başlık; "- " madde, "1. " numaralı liste olur;
/// [metin](/adres) bağlantıya, **metin** kalına, *metin* italiğe döner. {anahtar} yer tutucuları verilen değerlerle doldurulur. Her şey encode edilir.
/// </summary>
public static partial class RichTextHtml
{
    public static IHtmlContent Render(string? text, IReadOnlyDictionary<string, string>? values = null)
    {
        var source = (text ?? "").Replace("\r\n", "\n");

        if (values is not null)
        {
            source = Placeholder().Replace(source, m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);
        }

        var html = new StringBuilder();

        foreach (var block in source.Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var lines = block.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            if (lines.Length == 1 && lines[0].StartsWith("## "))
            {
                html.Append("<h2>").Append(Inline(lines[0][3..])).Append("</h2>");
            }
            else if (lines.All(l => l.StartsWith("- ")))
            {
                html.Append("<ul>");
                foreach (var l in lines) html.Append("<li>").Append(Inline(l[2..])).Append("</li>");
                html.Append("</ul>");
            }
            else if (lines.All(l => Numbered().IsMatch(l)))
            {
                html.Append("<ol>");
                foreach (var l in lines) html.Append("<li>").Append(Inline(Numbered().Replace(l, ""))).Append("</li>");
                html.Append("</ol>");
            }
            else
            {
                html.Append("<p>").Append(string.Join("<br />", lines.Select(Inline))).Append("</p>");
            }
        }

        return new HtmlString(html.ToString());
    }

    private static string Inline(string text)
    {
        using var writer = new StringWriter();
        SiteTextHtml.Format(text).WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
        return writer.ToString();
    }

    [GeneratedRegex(@"\{([a-z]+)\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"^\d+[.)]\s+")]
    private static partial Regex Numbered();
}
