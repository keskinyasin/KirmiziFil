using KirmiziFil.Entities;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>Etkinlikler: liste, ekleme, düzenleme, onay akışı ve silme.</summary>
[RequirePermission(EditorPermissions.Events)]
[Route("admin/etkinlikler")]
public class EventsController : AdminControllerBase
{
    private const string Noun = "Etkinlik";

    private readonly IEventAdminService _events;

    public EventsController(IEventAdminService events)
    {
        _events = events;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(ContentState? durum)
    {
        var all = await _events.GetAllAsync(ContentActor);

        // Yaklaşanlar önce (en yakın tarih), geçmişler en sonda (en yeni önce).
        var upcoming = all.Where(e => !e.IsPast).OrderBy(e => e.StartDate);
        var past = all.Where(e => e.IsPast).OrderByDescending(e => e.StartDate);
        var ordered = upcoming.Concat(past).ToList();

        return View(new EventListViewModel
        {
            AllItems = ordered,
            Filter = durum,
            Items = durum is null ? ordered : ordered.Where(e => e.State == durum).ToList()
        });
    }

    /// <param name="tarih">Takvimden bir güne tıklanınca o gün (yyyy-MM-dd).</param>
    [HttpGet("yeni")]
    public async Task<IActionResult> Create(DateTime? tarih)
    {
        var day = tarih?.Date is DateTime d && d >= DateTime.Today ? d : DateTime.Today.AddDays(7);
        var start = day.AddHours(19);
        var form = new EventFormModel { StartDate = start, EndDate = start.AddHours(2) };

        // Her şey Kırmızı Fil'de: yer kendiliğinden yazılır, başka yerdeyse değiştirilir
        var (location, locationEn) = await DefaultLocationAsync();
        form.Location = location;
        form.English.Location = locationEn;

        return View("Edit", await BuildNewViewModelAsync(form));
    }

    [HttpPost("yeni")]
    public async Task<IActionResult> Create([Bind(Prefix = "Form")] EventFormModel form, ContentSaveAction saveAction,
        [FromServices] ICalendarService calendar)
    {
        ValidateCapacity(form);

        if (!ModelState.IsValid)
        {
            return View("Edit", await BuildNewViewModelAsync(form));
        }

        if (await ConflictsAsync(calendar, form, null, blocking: true) is { } conflicts)
        {
            var vm = await BuildNewViewModelAsync(form);
            conflicts.PendingAction = saveAction;
            vm.Conflicts = conflicts;
            return View("Edit", vm);
        }

        var result = await _events.CreateAsync(form.ToDto(), saveAction, ContentActor);

        if (!result.Succeeded)
        {
            AddModelErrors(result.Errors);
            return View("Edit", await BuildNewViewModelAsync(form));
        }

        Flash(ReviewMessage(saveAction, Noun));

        return saveAction == ContentSaveAction.SubmitForReview
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Edit), new { id = result.Id });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Edit(int id, [FromServices] ICalendarService calendar)
    {
        var editor = await _events.GetForEditAsync(id, ContentActor);

        if (editor is null)
        {
            return NotFound();
        }

        if (!editor.CanEdit)
        {
            Flash("Bu etkinliği düzenleme yetkin yok. Editörler yalnızca kendi oluşturdukları ve henüz yayınlanmamış etkinlikleri düzenleyebilir.", isError: true);
            return RedirectToAction(nameof(Index));
        }

        var model = await BuildViewModelAsync(editor, EventFormModel.FromDto(editor.Item), null);

        // Bilinen çakışma: bilgi olarak göster, kutu işaretli gelir
        model.Conflicts = await ConflictsAsync(calendar, model.Form, id, blocking: false);
        return View(model);
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> Edit(
        int id,
        [Bind(Prefix = "Form")] EventFormModel form,
        ContentSaveAction saveAction,
        string? reviewNote,
        [FromServices] ICalendarService calendar)
    {
        var editor = await _events.GetForEditAsync(id, ContentActor);

        if (editor is null)
        {
            return NotFound();
        }

        ValidateCapacity(form);

        if (!ModelState.IsValid)
        {
            return View(await BuildViewModelAsync(editor, form, reviewNote));
        }

        if (saveAction != ContentSaveAction.RequestChanges
            && await ConflictsAsync(calendar, form, id, blocking: true) is { } conflicts)
        {
            var vm = await BuildViewModelAsync(editor, form, reviewNote);
            conflicts.PendingAction = saveAction;
            vm.Conflicts = conflicts;
            return View(vm);
        }

        var result = await _events.UpdateAsync(id, form.ToDto(), saveAction, reviewNote, ContentActor);

        if (!result.Succeeded)
        {
            AddModelErrors(result.Errors);
            return View(await BuildViewModelAsync(editor, form, reviewNote));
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
        var result = await _events.DeleteAsync(id, ContentActor);
        Flash(result.Succeeded ? "Etkinlik silindi." : string.Join(" ", result.Errors), !result.Succeeded);

        return result.Succeeded
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Edit), new { id });
    }

    private void ValidateCapacity(EventFormModel form)
    {
        var needsCapacity = form.RequiresRegistration && !form.UnlimitedCapacity;

        if (needsCapacity && form.Capacity is null)
        {
            ModelState.AddModelError("Form.Capacity", "Kontenjanı yaz ya da \"Sınırsız\"ı işaretle.");
        }

        if (!needsCapacity)
        {
            ModelState.Remove("Form.Capacity");
        }
    }

    /// <summary>Aynı saatte başka buluşma varsa uyarı (kaydederken onaylanmamışsa kaydetmeyi durdurur).</summary>
    private static async Task<ConflictPanelViewModel?> ConflictsAsync(ICalendarService calendar, EventFormModel form, int? id, bool blocking)
    {
        if (form.StartDate is not DateTime start)
        {
            return null;
        }

        var items = await calendar.FindConflictsAsync(new[] { (start, form.EndDate) }, RegistrationTarget.Event, id);
        return ConflictPanelViewModel.For(items, form.AcknowledgedConflicts, blocking, "buluşma");
    }

    private async Task<EventEditViewModel> BuildNewViewModelAsync(EventFormModel form)
    {
        return new EventEditViewModel
        {
            Form = form,
            Categories = await _events.GetCategoriesAsync(),
            Review = new ReviewPanelViewModel { IsAdmin = ContentActor.IsAdmin, IsNew = true, Noun = "etkinlik" }
        };
    }

    private async Task<EventEditViewModel> BuildViewModelAsync(EventEditorDto editor, EventFormModel form, string? newReviewNote)
    {
        return new EventEditViewModel
        {
            Id = editor.Id,
            Form = form,
            Categories = await _events.GetCategoriesAsync(),
            LiveUrl = editor.State == ContentState.Published ? "/etkinlikler/" + editor.Item.Slug : null,
            Confirmed = editor.Confirmed,
            Waitlisted = editor.Waitlisted,
            Review = new ReviewPanelViewModel
            {
                State = editor.State,
                IsAdmin = ContentActor.IsAdmin,
                ReviewNote = editor.ReviewNote,
                SubmittedAt = editor.SubmittedAt,
                NewReviewNote = newReviewNote,
                Noun = "etkinlik"
            }
        };
    }
}
