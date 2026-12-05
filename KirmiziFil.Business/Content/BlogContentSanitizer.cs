using Ganss.Xss;

namespace KirmiziFil.Business.Content;

/// <summary>
/// Blog yazılarının HTML içeriğini temizler.
/// İzin verilenler: paragraf, ara başlık (h2, h3), kalın, italik, altı çizili, üstü çizili,
/// liste, alıntı, link, görsel, yatay çizgi, üst/alt simge, dipnot (small) ve metin hizalama.
/// Yazı tipi, punto, renk gibi biçimler silinir; böylece her yazı sitenin sabit tipografisiyle görünür.
/// Ayrıca zararlı kodlar (script, olay öznitelikleri, javascript: linkleri) temizlenir.
/// </summary>
public static class BlogContentSanitizer
{
    private static readonly HtmlSanitizer Sanitizer = Create();

    private static HtmlSanitizer Create()
    {
        var options = HtmlSanitizerOptions.Empty();

        foreach (var tag in new[]
        {
            "p", "br", "h2", "h3", "strong", "b", "em", "i", "u", "s",
            "ul", "ol", "li", "blockquote", "a", "img", "figure", "figcaption",
            "hr", "sup", "sub", "small"
        })
        {
            options.AllowedTags.Add(tag);
        }

        foreach (var attribute in new[] { "href", "src", "alt", "title", "style" })
        {
            options.AllowedAttributes.Add(attribute);
        }

        // Stil olarak yalnızca hizalamaya izin verilir
        options.AllowedCssProperties.Add("text-align");

        options.UriAttributes.Add("href");
        options.UriAttributes.Add("src");

        options.AllowedSchemes.Add("http");
        options.AllowedSchemes.Add("https");
        options.AllowedSchemes.Add("mailto");

        return new HtmlSanitizer(options);
    }

    public static string Sanitize(string html)
    {
        return string.IsNullOrWhiteSpace(html) ? "" : Sanitizer.Sanitize(html);
    }
}
