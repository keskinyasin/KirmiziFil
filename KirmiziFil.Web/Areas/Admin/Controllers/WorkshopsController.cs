using KirmiziFil.Entities;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>Atölyeler: liste, ekleme, düzenleme (oturumlar), onay akışı ve silme.</summary>
[RequirePermission(EditorPermissions.Workshops)]
[Route("admin/atolyeler")]
public class WorkshopsController : WorkshopKindControllerBase
{
    public WorkshopsController(IWorkshopAdminService workshops) : base(workshops)
    {
    }

    protected override WorkshopKind Kind => WorkshopKind.Workshop;
}

/// <summary>Kurslar: atölye altyapısı (kayıt, bekleme listesi, onay) + ders programı, seviye, taksit.</summary>
[RequirePermission(EditorPermissions.Courses)]
[Route("admin/kurslar")]
public class CoursesController : WorkshopKindControllerBase
{
    public CoursesController(IWorkshopAdminService workshops) : base(workshops)
    {
    }

    protected override WorkshopKind Kind => WorkshopKind.Course;
}

/// <summary>Atölye ve kurs panel ekranlarının ortak davranışı (görünümler Views/Workshops'tadır).</summary>
public abstract class WorkshopKindControllerBase : AdminControllerBase
{
    private const string EditView = "~/Areas/Admin/Views/Workshops/Edit.cshtml";
    private const string IndexView = "~/Areas/Admin/Views/Workshops/Index.cshtml";

    private readonly IWorkshopAdminService _workshops;

    protected WorkshopKindControllerBase(IWorkshopAdminService workshops)
    {
        _workshops = workshops;
    }

    protected abstract WorkshopKind Kind { get; }

    private bool IsCourse => Kind == WorkshopKind.Course;
    private string Noun => IsCourse ? "Kurs" : "Atölye";

    [HttpGet("")]
    public async Task<IActionResult> Index(ContentState? durum)
    {
        var all = await _workshops.GetAllAsync(ContentActor, Kind);

        // Yaklaşanlar önce (en yakın tarih), geçmişler en sonda (en yeni önce).
        var upcoming = all.Where(w => !w.IsPast).OrderBy(w => w.FirstSession ?? DateTime.MaxValue);
        var past = all.Where(w => w.IsPast).OrderByDescending(w => w.FirstSession);
        var ordered = upcoming.Concat(past).ToList();

        return View(IndexView, new WorkshopListViewModel
        {
            Kind = Kind,
            AllItems = ordered,
            Filter = durum,
            Items = durum is null ? ordered : ordered.Where(w => w.State == durum).ToList()
        });
    }

    /// <param name="tarih">Takvimden bir güne tıklanınca o gün (yyyy-MM-dd).</param>
    [HttpGet("yeni")]
    public async Task<IActionResult> Create(DateTime? tarih)
    {
        var day = tarih?.Date is DateTime d && d >= DateTime.Today ? d : DateTime.Today.AddDays(7);
        var start = day.AddHours(IsCourse ? 19 : 14);
        var form = new WorkshopFormModel();

        // Her şey Kırmızı Fil'de: yer kendiliğinden yazılır, başka yerdeyse değiştirilir
        var (location, locationEn) = await DefaultLocationAsync();
        form.Location = location;
        form.English.Location = locationEn;

        // Kurs en az 2 dersle açılır ("+ Ders ekle" ile çoğaltılır); ilk dersin tarihi değişince diğerleri haftalık kayar.
        var count = IsCourse ? MinCourseLessons : 1;

        for (var i = 0; i < count; i++)
        {
            var s = start.AddDays(7 * i);
            form.Sessions.Add(new SessionFormModel { StartDate = s, EndDate = s.AddHours(2) });
        }

        return View(EditView, BuildNewViewModel(form));
    }

    [HttpPost("yeni")]
    public async Task<IActionResult> Create([Bind(Prefix = "Form")] WorkshopFormModel form, ContentSaveAction saveAction,
        [FromServices] ICalendarService calendar)
    {
        ValidateCapacity(form);

        if (!ModelState.IsValid)
        {
            return View(EditView, BuildNewViewModel(form));
        }

        if (await ConflictsAsync(calendar, form, null, blocking: true) is { } conflicts)
        {
            var vm = BuildNewViewModel(form);
            conflicts.PendingAction = saveAction;
            vm.Conflicts = conflicts;
            return View(EditView, vm);
        }

        var dto = form.ToDto();
        dto.Kind = Kind;
        var result = await _workshops.CreateAsync(dto, saveAction, ContentActor);

        if (!result.Succeeded)
        {
            AddModelErrors(result.Errors);
            return View(EditView, BuildNewViewModel(form));
        }

        Flash(ReviewMessage(saveAction, Noun));

        return saveAction == ContentSaveAction.SubmitForReview
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Edit), new { id = result.Id });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Edit(int id, [FromServices] ICalendarService calendar)
    {
        var editor = await _workshops.GetForEditAsync(id, ContentActor);

        if (editor is null)
        {
            return NotFound();
        }

        // Atölye adresinden kurs açılmasın (ya da tersi): doğru bölüme yönlendir.
        if (editor.Item.Kind != Kind)
        {
            return Redirect($"/admin/{(editor.Item.Kind == WorkshopKind.Course ? "kurslar" : "atolyeler")}/{id}");
        }

        if (!editor.CanEdit)
        {
            Flash($"Bunu düzenleme yetkin yok. Editörler yalnızca kendi oluşturdukları ve henüz yayınlanmamış {(IsCourse ? "kursları" : "atölyeleri")} düzenleyebilir.", isError: true);
            return RedirectToAction(nameof(Index));
        }

        var model = BuildViewModel(editor, WorkshopFormModel.FromDto(editor.Item), null);

        // Bilinen çakışma: bilgi olarak göster, kutu işaretli gelir (her kayıtta yeniden sorulmaz)
        model.Conflicts = await ConflictsAsync(calendar, model.Form, id, blocking: false);
        return View(EditView, model);
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> Edit(
        int id,
        [Bind(Prefix = "Form")] WorkshopFormModel form,
        ContentSaveAction saveAction,
        string? reviewNote,
        [FromServices] ICalendarService calendar)
    {
        var editor = await _workshops.GetForEditAsync(id, ContentActor);

        if (editor is null || editor.Item.Kind != Kind)
        {
            return NotFound();
        }

        ValidateCapacity(form);

        if (!ModelState.IsValid)
        {
            return View(EditView, BuildViewModel(editor, form, reviewNote));
        }

        if (saveAction != ContentSaveAction.RequestChanges
            && await ConflictsAsync(calendar, form, id, blocking: true) is { } conflicts)
        {
            var vm = BuildViewModel(editor, form, reviewNote);
            conflicts.PendingAction = saveAction;
            vm.Conflicts = conflicts;
            return View(EditView, vm);
        }

        var dto = form.ToDto();
        dto.Kind = Kind;
        var result = await _workshops.UpdateAsync(id, dto, saveAction, reviewNote, ContentActor);

        if (!result.Succeeded)
        {
            AddModelErrors(result.Errors);
            return View(EditView, BuildViewModel(editor, form, reviewNote));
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
        Flash(result.Succeeded ? $"{Noun} silindi." : string.Join(" ", result.Errors), !result.Succeeded);

        return result.Succeeded
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Edit), new { id });
    }

    /// <summary>Kurslarda en az bu kadar ders olmalı.</summary>
    private const int MinCourseLessons = 2;

    private void ValidateCapacity(WorkshopFormModel form)
    {
        if (IsCourse && form.Sessions.Count(s => s.StartDate is not null) < MinCourseLessons)
        {
            ModelState.AddModelError("", $"Kursta en az {MinCourseLessons} ders olmalı. Ders programına “+ Ders ekle” ile ders ekle (tek buluşmalık bir şeyse atölye olarak aç).");
        }

        if (!form.UnlimitedCapacity && form.Capacity is null)
        {
            ModelState.AddModelError("Form.Capacity", "Kontenjanı yaz ya da \"Sınırsız\"ı işaretle.");
        }

        if (form.UnlimitedCapacity)
        {
            ModelState.Remove("Form.Capacity");
        }
    }

    /// <summary>Aynı saatte başka buluşma varsa uyarı (kaydederken onaylanmamışsa kaydetmeyi durdurur).</summary>
    private async Task<ConflictPanelViewModel?> ConflictsAsync(ICalendarService calendar, WorkshopFormModel form, int? id, bool blocking)
    {
        var slots = form.Sessions
            .Where(s => s.StartDate is not null)
            .Select(s => (s.StartDate!.Value, s.EndDate))
            .ToList();

        var items = await calendar.FindConflictsAsync(slots, RegistrationTarget.Workshop, id);
        return ConflictPanelViewModel.For(items, form.AcknowledgedConflicts, blocking, IsCourse ? "ders" : "buluşma");
    }

    private WorkshopEditViewModel BuildNewViewModel(WorkshopFormModel form)
    {
        return new WorkshopEditViewModel
        {
            Kind = Kind,
            Form = form,
            Review = new ReviewPanelViewModel { IsAdmin = ContentActor.IsAdmin, IsNew = true, Noun = Noun.ToLowerInvariant() }
        };
    }

    private WorkshopEditViewModel BuildViewModel(WorkshopEditorDto editor, WorkshopFormModel form, string? newReviewNote)
    {
        return new WorkshopEditViewModel
        {
            Kind = Kind,
            Id = editor.Id,
            Form = form,
            LiveUrl = editor.State == ContentState.Published ? ActivityKinds.PublicPath(Kind, editor.Item.Slug ?? "") : null,
            Confirmed = editor.Confirmed,
            Waitlisted = editor.Waitlisted,
            Review = new ReviewPanelViewModel
            {
                State = editor.State,
                IsAdmin = ContentActor.IsAdmin,
                ReviewNote = editor.ReviewNote,
                SubmittedAt = editor.SubmittedAt,
                NewReviewNote = newReviewNote,
                Noun = Noun.ToLowerInvariant()
            }
        };
    }
}
