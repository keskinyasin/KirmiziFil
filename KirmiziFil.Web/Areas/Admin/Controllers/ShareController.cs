using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// "Paylaşıma hazırla": Instagram gönderi (4:5) ve hikâye (9:16) görselleri,
/// Instagram / Facebook / X / WhatsApp için hazır metinler.
/// Görseller tarayıcıda (canvas) çizilir; sunucuya bir şey kaydedilmez.
/// </summary>
[Route("admin/paylas/{kind:regex(^(blog|atolyeler|etkinlikler)$)}/{id:int}")]
public class ShareController : AdminControllerBase
{
    private readonly IShareKitService _shareKit;

    public ShareController(IShareKitService shareKit)
    {
        _shareKit = shareKit;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string kind, int id)
    {
        var target = kind switch
        {
            "atolyeler" => ShareTarget.Workshop,
            "etkinlikler" => ShareTarget.Event,
            _ => ShareTarget.Blog
        };

        var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        var kit = await _shareKit.GetAsync(target, id, baseUrl);

        if (kit is null)
        {
            return NotFound();
        }

        return View(new ShareKitPageViewModel
        {
            Kit = kit,
            EditUrl = $"/admin/{kind}/{id}",
            Domain = Request.Host.Host.Replace("www.", "")
        });
    }
}
