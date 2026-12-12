using System.Net;
using System.Text;
using KirmiziFil.Dto;
using Microsoft.AspNetCore.Html;

namespace KirmiziFil.Web.ViewModels;

/// <summary>Arama sonucunda eşleşen kelimeleri &lt;mark&gt; ile vurgular (boşluk eklemeden, metni kodlayarak).</summary>
public static class SearchHtml
{
    public static IHtmlContent Render(IEnumerable<TextPart> parts)
    {
        var sb = new StringBuilder();

        foreach (var part in parts)
        {
            var text = WebUtility.HtmlEncode(part.Text);
            sb.Append(part.Match ? $"<mark>{text}</mark>" : text);
        }

        return new HtmlString(sb.ToString());
    }
}
