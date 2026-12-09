using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Html;

namespace KirmiziFil.Web.Areas.Admin.Models;

/// <summary>
/// Grafiklerdeki SVG yazı etiketi. Razor bu etiketin adını kendi komutu sandığı için
/// görünümde yazılamıyor; burada üretilip görünüme hazır HTML olarak verilir.
/// </summary>
public static class SvgText
{
    public static IHtmlContent Centered(double x, double y, string cssClass, string content)
    {
        var ci = CultureInfo.InvariantCulture;

        return new HtmlString(
            $"<text x=\"{x.ToString("0.#", ci)}\" y=\"{y.ToString("0.#", ci)}\" text-anchor=\"middle\" class=\"{WebUtility.HtmlEncode(cssClass)}\">"
            + WebUtility.HtmlEncode(content)
            + "</text>");
    }
}
