using KirmiziFil.Business.Identity;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// "Paylaşıma hazırla": Instagram gönderi (4:5) ve hikâye (9:16) görselleri,
/// Instagram / Facebook / X / WhatsApp için hazır metinler.
/// Görseller tarayıcıda (canvas) çizilir. Elle yapılan değişiklikler paylaşım taslağı olarak kaydedilir;
/// editörünkiler yönetici onayından sonra indirilebilir ve paylaşılabilir.
/// </summary>
[RequirePermission(EditorPermissions.ShareEdit | EditorPermissions.SharePublish)]
[Route("admin/paylas/{kind:regex(^(blog|atolyeler|etkinlikler)$)}/{id:int}")]
public class ShareController : AdminControllerBase
{
    private readonly IShareKitService _shareKit;

    public ShareController(IShareKitService shareKit)
    {
        _shareKit = shareKit;
    }

    private string BaseUrl => $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

    public static ShareTarget TargetOf(string kind) => kind switch
    {
        "atolyeler" => ShareTarget.Workshop,
        "etkinlikler" => ShareTarget.Event,
        _ => ShareTarget.Blog
    };

    public static string KindOf(ShareTarget target) => target switch
    {
        ShareTarget.Workshop => "atolyeler",
        ShareTarget.Event => "etkinlikler",
        _ => "blog"
    };

    [HttpGet("")]
    public async Task<IActionResult> Index(string kind, int id)
    {
        var kit = await _shareKit.GetAsync(TargetOf(kind), id, BaseUrl);

        if (kit is null)
        {
            return NotFound();
        }

        var isAdmin = User.IsInRole(AppRoles.Admin);
        var approved = kit.DraftStatus is null or ShareDraftStatus.Approved;
        string? blocked = null;

        if (!isAdmin)
        {
            if (!User.Can(EditorPermissions.SharePublish))
            {
                blocked = "İndirme ve paylaşım iznin yok. Hazırladığın paylaşımı onaya gönderebilirsin.";
            }
            else if (!kit.IsLive)
            {
                blocked = "İçerik yayına girmeden indirme ve paylaşım açılmaz.";
            }
            else if (!approved)
            {
                blocked = "Bu paylaşımdaki değişiklikler onaylanınca indirme ve paylaşım açılır.";
            }
        }

        return View(new ShareKitPageViewModel
        {
            Kit = kit,
            EditUrl = $"/admin/{kind}/{id}",
            Domain = Request.Host.Host.Replace("www.", ""),
            IsAdmin = isAdmin,
            CanEdit = User.Can(EditorPermissions.ShareEdit),
            CanPublish = blocked is null,
            PublishBlockedReason = blocked
        });
    }

    [HttpPost("")]
    public async Task<IActionResult> Save(string kind, int id, ShareKitEditDto form, ShareSaveAction saveAction, string? reviewNote)
    {
        var needsEdit = saveAction is ShareSaveAction.Save or ShareSaveAction.SubmitForReview or ShareSaveAction.Reset;

        if (needsEdit && !User.Can(EditorPermissions.ShareEdit))
        {
            return Forbid();
        }

        var result = await _shareKit.SaveAsync(TargetOf(kind), id, form, saveAction, reviewNote, BaseUrl, ContentActor);

        Flash(result.Succeeded ? result.Message ?? "Kaydedildi." : string.Join(" ", result.Errors), !result.Succeeded);
        return RedirectToAction(nameof(Index), new { kind, id });
    }
}
