using KirmiziFil.Business.Translation;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>Formlardaki "Türkçeden çevir" düğmesi: Türkçe metinleri DeepL ile İngilizceye çevirir.</summary>
[Route("admin/ceviri")]
public class TranslateController : AdminControllerBase
{
    private readonly ITranslationService _translation;

    public TranslateController(ITranslationService translation)
    {
        _translation = translation;
    }

    public sealed class TranslateRequest
    {
        public List<string> Texts { get; set; } = new();

        /// <summary>Metinler HTML (blog içeriği).</summary>
        public bool Html { get; set; }

        /// <summary>"en" (varsayılan: Türkçeden İngilizceye) ya da "tr" (İngilizceden Türkçeye).</summary>
        public string? To { get; set; }
    }

    [HttpPost("")]
    public async Task<IActionResult> Translate([FromBody] TranslateRequest request, CancellationToken cancellationToken)
    {
        if (request.Texts.Count is 0 or > 100)
        {
            return BadRequest(new { error = "Çevrilecek metin yok." });
        }

        var result = request.To == "tr"
            ? await _translation.ToTurkishAsync(request.Texts, request.Html, cancellationToken)
            : await _translation.ToEnglishAsync(request.Texts, request.Html, cancellationToken);

        return result.Succeeded
            ? Json(new { texts = result.Texts })
            : Json(new { error = result.Error });
    }
}
