using KirmiziFil.Business.Content;
using KirmiziFil.Business.Services;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace KirmiziFil.Web.TagHelpers;

/// <summary>
/// Logo simgesi: panelden (Görseller) yüklendiyse o görsel, yoksa yerleşik fil çizimi (#icon-elephant).
/// Kullanım: &lt;kf-logo class="nav__logo-icon icon" viewbox="0 0 80 80" /&gt;
/// </summary>
[HtmlTargetElement("kf-logo", TagStructure = TagStructure.WithoutEndTag)]
public class LogoTagHelper : TagHelper
{
    private readonly ISiteImageService _siteImages;

    public LogoTagHelper(ISiteImageService siteImages)
    {
        _siteImages = siteImages;
    }

    /// <summary>Yerleşik çizimin viewBox'ı (görsel yüklendiyse kullanılmaz).</summary>
    [HtmlAttributeName("viewbox")]
    public string ViewBox { get; set; } = "0 0 80 80";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var images = await _siteImages.GetAsync();
        var cssClass = output.Attributes.TryGetAttribute("class", out var attribute) ? attribute.Value?.ToString() : null;
        output.TagMode = TagMode.StartTagAndEndTag;

        if (images.IsCustom(SiteImageKeys.Logo))
        {
            output.TagName = "img";
            output.TagMode = TagMode.SelfClosing;
            output.Attributes.SetAttribute("class", ((cssClass ?? "") + " logo-image").Trim());
            output.Attributes.SetAttribute("src", images.Url(SiteImageKeys.Logo));
            output.Attributes.SetAttribute("alt", "");
            output.Attributes.SetAttribute("aria-hidden", "true");
            output.Attributes.SetAttribute("decoding", "async");
            return;
        }

        output.TagName = "svg";
        output.Attributes.SetAttribute("viewBox", ViewBox);
        output.Attributes.SetAttribute("aria-hidden", "true");
        output.Content.SetHtmlContent("<use href=\"#icon-elephant\" />");
    }
}
