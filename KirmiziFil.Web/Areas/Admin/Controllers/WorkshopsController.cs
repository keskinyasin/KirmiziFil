using KirmiziFil.Entities;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>Atölyeler: liste, ekleme, düzenleme (oturumlar), onay akışı ve silme.</summary>
[RequirePermission(EditorPermissions.Workshops)]
[Route("admin/atolyeler")]
public class WorkshopsController : AdminControllerBase
{
    private const string Noun = "Atölye";

    private readonly IWorkshopAdminService _workshops;

    public WorkshopsController(IWorkshopAdminService workshops)
    {
        _workshops = workshops;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(ContentState? durum)
    {
        var all = await _workshops.GetAllAsync(ContentActor);

        // Yaklaşanlar önce (en yakın tarih), geçmişler en sonda (en yeni önce).
        var upcoming = all.Where(w => !w.IsPast).OrderBy(w => w.FirstSession ?? DateTime.MaxValue);
        var past = all.Where(w => w.IsPast).OrderByDescending(w => w.FirstSession);
        var ordered = upcoming.Concat(past).ToList();

        return View(new WorkshopListViewModel
        {
            AllItems = ordered,
            Filter = durum,
            Items = durum is null ? ordered : ordered.Where(w => w.State == durum).ToList()
        });
    }

    [HttpGet("yeni")]
    public IActionResult Create()
    {
        var start = DateTime.Today.AddDays(7).AddHours(14);
        var form = new WorkshopFormModel
        {
            Sessions = { new SessionFormModel { StartDate = start, EndDate = start.AddHours(2) } }
        };

        return View("Edit", BuildNewViewModel(form));
    }

    [HttpPost("yeni")]
    public async Task<IActionResult> Create([Bind(Prefix = "Form")] WorkshopFormModel form, ContentSaveAction saveAction)
    {
        ValidateCapacity(form);

        if (!ModelState.IsValid)
        {
            return View("Edit", BuildNewViewModel(form));
        }

        var result = await _workshops.CreateAsync(form.ToDto(), saveAction, ContentActor);

        if (!result.Succeeded)
        {
            AddModelErrors(result.Errors);
            return View("Edit", BuildNewViewModel(form));
        }

        Flash(ReviewMessage(saveAction, Noun));

        return saveAction == ContentSaveAction.SubmitForReview
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Edit), new { id = result.Id });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var editor = await _workshops.GetForEditAsync(id, ContentActor);

        if (editor is null)
        {
            return NotFound();
        }

        if (!editor.CanEdit)
        {
            Flash("Bu atölyeyi düzenleme yetkin yok. Editörler yalnızca kendi oluşturdukları ve henüz yayınlanmamış atölyeleri düzenleyebilir.", isError: true);
            return RedirectToAction(nameof(Index));
        }

        return View(BuildViewModel(editor, WorkshopFormModel.FromDto(editor.Item), null));
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> Edit(
        int id,
        [Bind(Prefix = "Form")] WorkshopFormModel form,
        ContentSaveAction saveAction,
        string? reviewNote)
    {
        var editor = await _workshops.GetForEditAsync(id, ContentActor);

        if (editor is null)
        {
            return NotFound();
        }

        ValidateCapacity(form);

        if (!ModelState.IsValid)
        {
            return View(BuildViewModel(editor, form, reviewNote));
        }

        var result = await _workshops.UpdateAsync(id, form.ToDto(), saveAction, reviewNote, ContentActor);

        if (!result.Succeeded)
        {
            AddModelErrors(result.Errors);
            return View(BuildViewModel(editor, form, reviewNote));
        }

        Flash(string.Join(" ", new[] { ReviewMessage(saveAction, Noun), result.Message }.Where(m => !string.IsNullOrEmpty(m))));

        return saveAction is ContentSaveAction.SubmitForReview or ContentSaveAction.RequestChanges
               || (saveAction == ContentSaveAction.Publish && editor.State == ContentState.PendingReview)
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost("{id:int}/sil")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _workshops.DeleteAsync(id, ContentActor);
        Flash(result.Succeeded ? "Atölye silindi." : string.Join(" ", result.Errors), !result.Succeeded);

        return result.Succeeded
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Edit), new { id });
    }

    private void ValidateCapacity(WorkshopFormModel form)
    {
        if (!form.UnlimitedCapacity && form.Capacity is null)
        {
            ModelState.AddModelError("Form.Capacity", "Kontenjanı yaz ya da \"Sınırsız\"ı işaretle.");
        }

        if (form.UnlimitedCapacity)
        {
            ModelState.Remove("Form.Capacity");
        }
    }

    private WorkshopEditViewModel BuildNewViewModel(WorkshopFormModel form)
    {
        return new WorkshopEditViewModel
        {
            Form = form,
            Review = new ReviewPanelViewModel { IsAdmin = ContentActor.IsAdmin, IsNew = true, Noun = "atölye" }
        };
    }

    private WorkshopEditViewModel BuildViewModel(WorkshopEditorDto editor, WorkshopFormModel form, string? newReviewNote)
    {
        return new WorkshopEditViewModel
        {
            Id = editor.Id,
            Form = form,
            LiveUrl = editor.State == ContentState.Published ? "/workshop/" + editor.Item.Slug : null,
            Confirmed = editor.Confirmed,
            Waitlisted = editor.Waitlisted,
            Review = new ReviewPanelViewModel
            {
                State = editor.State,
                IsAdmin = ContentActor.IsAdmin,
                ReviewNote = editor.ReviewNote,
                SubmittedAt = editor.SubmittedAt,
                NewReviewNote = newReviewNote,
                Noun = "atölye"
            }
        };
    }
}
