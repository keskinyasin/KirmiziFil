using KirmiziFil.Business.Services;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// Onay bekleyenler: editörlerin onaya gönderdiği blog yazıları, atölyeler, etkinlikler ve paylaşım paketleri.
/// Telefonda da rahat kullanılacak önizleme ve büyük butonlar (Onayla / Düzeltme iste / Düzenle / Sil).
/// </summary>
[Route("admin/onay")]
[Authorize(Roles = AppRoles.Admin)]
public class ReviewController : AdminControllerBase
{
    private readonly IReviewQueueService _queue;

    public ReviewController(IReviewQueueService queue)
    {
        _queue = queue;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        return View(await _queue.GetPendingAsync());
    }

    [HttpGet("{kind:regex(^(blog|atolyeler|kurslar|etkinlikler)$)}/{id:int}")]
    public async Task<IActionResult> Preview(string kind, int id)
    {
        var preview = await _queue.GetPreviewAsync(ShareController.TargetOf(kind), id);
        return preview is null ? NotFound() : View(preview);
    }

    [HttpPost("{kind:regex(^(blog|atolyeler|kurslar|etkinlikler)$)}/{id:int}/onayla")]
    public async Task<IActionResult> Approve(string kind, int id)
    {
        var result = await _queue.ApproveAsync(ShareController.TargetOf(kind), id, ContentActor);
        return Done(result.Succeeded, result.Message, result.Errors, kind, id);
    }

    [HttpPost("{kind:regex(^(blog|atolyeler|kurslar|etkinlikler)$)}/{id:int}/duzeltme")]
    public async Task<IActionResult> RequestChanges(string kind, int id, string? reviewNote)
    {
        var result = await _queue.RequestChangesAsync(ShareController.TargetOf(kind), id, reviewNote, ContentActor);
        return Done(result.Succeeded, result.Message, result.Errors, kind, id);
    }

    [HttpPost("{kind:regex(^(blog|atolyeler|kurslar|etkinlikler)$)}/{id:int}/sil")]
    public async Task<IActionResult> Delete(string kind, int id)
    {
        var result = await _queue.DeleteAsync(ShareController.TargetOf(kind), id, ContentActor);
        return Done(result.Succeeded, "Silindi.", result.Errors, kind, id);
    }

    /// <summary>Başarılıysa listeye döner; değilse önizlemede hatayı gösterir.</summary>
    private IActionResult Done(bool ok, string? message, IReadOnlyList<string> errors, string kind, int id)
    {
        if (ok)
        {
            Flash(message ?? "Tamam.");
            return RedirectToAction(nameof(Index));
        }

        Flash(string.Join(" ", errors), true);
        return RedirectToAction(nameof(Preview), new { kind, id });
    }
}
