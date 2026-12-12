using System.Globalization;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// Toplantı notları: ekip/gönüllü toplantıları, etkinlik sonrası raporlar, dış toplantılar.
/// Katılımcılar, gündem, notlar ve takip edilen kararlar; şablonlar; yıllara göre arşiv;
/// PDF, WhatsApp/e-posta metni, katılımcılara e-posta.
/// </summary>
[RequirePermission(EditorPermissions.Meetings)]
[Route("admin/toplantilar")]
public class MeetingsController : AdminControllerBase
{
    private readonly IMeetingService _meetings;

    public MeetingsController(IMeetingService meetings)
    {
        _meetings = meetings;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? tur, string? yil, string? q, int sayfa = 1)
    {
        var kind = MeetingKinds.FromSlug(tur);
        var years = await _meetings.GetYearsAsync();
        int? year = int.TryParse(yil, out var y) && years.Contains(y) ? y : null;
        var unclear = await _meetings.GetDecisionsAsync(KirmiziFil.DataAccess.Repositories.DecisionFilter.Unclear, null, 1, 5);

        return View(new MeetingIndexViewModel
        {
            Kind = kind,
            Year = year,
            Years = years,
            Search = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
            Page = await _meetings.GetPageAsync(kind, year, q, sayfa),
            Unclear = unclear.Items,
            UnclearTotal = unclear.TotalCount,
            Templates = await _meetings.GetTemplatesAsync()
        });
    }

    // ---------------- Kararlar ----------------

    [HttpGet("kararlar")]
    public async Task<IActionResult> Decisions(string? durum, string? yil, int sayfa = 1)
    {
        var years = await _meetings.GetYearsAsync();
        int? year = int.TryParse(yil, out var y) && years.Contains(y) ? y : null;
        var filter = MeetingDecisionsViewModel.Filters.Any(f => f.Slug == durum) ? durum! : "belirsiz";

        return View(new MeetingDecisionsViewModel
        {
            Filter = filter,
            Year = year,
            Years = years,
            Page = await _meetings.GetDecisionsAsync(MeetingDecisionsViewModel.Parse(filter), year, sayfa)
        });
    }

    /// <summary>Kararın durumunu değiştirir; donus: geri dönülecek panel adresi.</summary>
    [HttpPost("karar/{id:int}/durum")]
    public async Task<IActionResult> SetDecisionStatus(int id, DecisionStatus status, string? note, string? donus)
    {
        var result = await _meetings.SetDecisionStatusAsync(id, status, note, CurrentUserId);

        if (!result.Succeeded)
        {
            Flash(string.Join(" ", result.Errors), isError: true);
        }

        var back = !string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus) && donus.StartsWith("/admin/toplantilar")
            ? donus
            : $"/admin/toplantilar/{result.Id}";

        return Redirect(back + (back.Contains('#') ? "" : $"#karar-{id}"));
    }

    // ---------------- Not ----------------

    [HttpGet("yeni")]
    public async Task<IActionResult> New(string? tur, string? tarih, string? etkinlik, int? sablon)
    {
        var now = DateTime.Now;
        var start = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0);

        if (DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
        {
            start = day.Date.AddHours(18);
        }

        var form = new MeetingFormModel
        {
            Kind = MeetingKinds.FromSlug(tur) ?? MeetingKind.Team,
            StartsAt = start
        };

        // Notu yazan kişi ilk katılımcı olarak gelsin
        var people = await _meetings.GetPanelPeopleAsync();
        var me = people.FirstOrDefault(p => p.UserId == CurrentUserId);

        if (me is not null)
        {
            form.Participants.Add(new MeetingParticipantRow { Name = me.Name, Email = me.Email, UserId = me.UserId });
        }

        var templates = await _meetings.GetTemplatesAsync();
        var template = sablon is int templateId ? templates.FirstOrDefault(t => t.Id == templateId) : null;

        if (template is not null)
        {
            form.ApplyTemplate(template);
        }

        if (await _meetings.GetActivityInfoAsync(etkinlik) is { } activity)
        {
            form.Kind = MeetingKind.ActivityReport;
            form.ActivityKey = activity.Key;
            form.Title = $"{activity.Title} – değerlendirme";
            form.Location ??= activity.Location;
        }

        var model = await EditModel(null, form, people, templates);
        model.TemplateId = template?.Id;
        return View("Edit", model);
    }

    [HttpPost("yeni")]
    public Task<IActionResult> New([Bind(Prefix = "Form")] MeetingFormModel form) => Save(null, form);

    [HttpGet("{id:int}/duzenle")]
    public async Task<IActionResult> Edit(int id)
    {
        var meeting = await _meetings.GetAsync(id);

        if (meeting is null)
        {
            return NotFound();
        }

        return View(await EditModel(id, MeetingFormModel.FromDto(meeting)));
    }

    [HttpPost("{id:int}/duzenle")]
    public Task<IActionResult> Edit(int id, [Bind(Prefix = "Form")] MeetingFormModel form) => Save(id, form);

    private async Task<IActionResult> Save(int? id, MeetingFormModel form)
    {
        if (ModelState.IsValid)
        {
            var result = await _meetings.SaveAsync(id, form.ToDto(), CurrentUserId);

            if (result.Succeeded)
            {
                Flash(id is null ? "Toplantı notu kaydedildi. Aşağıdan paylaşabilirsin." : "Değişiklikler kaydedildi.");
                return Redirect($"/admin/toplantilar/{result.Id}");
            }

            AddModelErrors(result.Errors);
        }

        return View("Edit", await EditModel(id, form));
    }

    private async Task<MeetingEditViewModel> EditModel(int? id, MeetingFormModel form, List<PanelPersonDto>? people = null, List<MeetingTemplateDto>? templates = null)
    {
        var activities = await _meetings.GetActivityOptionsAsync();

        // Eski bir etkinliğe bağlıysa listede yine görünsün
        if (form.ActivityKey is string key && activities.All(a => a.Key != key) && await _meetings.GetActivityInfoAsync(key) is { } info)
        {
            activities.Insert(0, new MeetingActivityOptionDto(key, info.Title, info.Start ?? DateTime.Today, key.StartsWith('e') ? "Etkinlik" : "Atölye/kurs"));
        }

        return new MeetingEditViewModel
        {
            Id = id,
            Form = form,
            Activities = activities,
            People = people ?? await _meetings.GetPanelPeopleAsync(),
            Templates = id is null ? templates ?? await _meetings.GetTemplatesAsync() : new()
        };
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var meeting = await _meetings.GetAsync(id);

        if (meeting is null)
        {
            return NotFound();
        }

        return View(new MeetingDetailViewModel
        {
            Meeting = meeting,
            PanelUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/admin/toplantilar/{id}"
        });
    }

    /// <summary>Yazdırılabilir tutanak (tarayıcıdan "PDF olarak kaydet").</summary>
    [HttpGet("{id:int}/yazdir")]
    public async Task<IActionResult> Print(int id)
    {
        var meeting = await _meetings.GetAsync(id);
        return meeting is null ? NotFound() : View(meeting);
    }

    [HttpPost("{id:int}/eposta")]
    public async Task<IActionResult> Email(int id)
    {
        var result = await _meetings.EmailParticipantsAsync(id);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect($"/admin/toplantilar/{id}#paylas");
    }

    [HttpPost("{id:int}/sil")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _meetings.DeleteAsync(id);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/sablon")]
    public async Task<IActionResult> SaveAsTemplate(int id)
    {
        var result = await _meetings.SaveAsTemplateAsync(id);

        if (!result.Succeeded)
        {
            Flash(string.Join(" ", result.Errors), isError: true);
            return Redirect($"/admin/toplantilar/{id}");
        }

        Flash("Şablon oluşturuldu. Adını ve içeriğini buradan düzenleyebilirsin.");
        return Redirect($"/admin/toplantilar/sablonlar/{result.Id}");
    }

    // ---------------- Şablonlar ----------------

    [HttpGet("sablonlar")]
    public async Task<IActionResult> Templates()
    {
        return View(await _meetings.GetTemplatesAsync());
    }

    [HttpPost("sablonlar/onerilen")]
    public async Task<IActionResult> AddSuggestedTemplates()
    {
        var count = await _meetings.AddSuggestedTemplatesAsync();
        Flash(count > 0 ? $"{count} şablon eklendi. İstediğin gibi değiştirebilirsin." : "Zaten şablonlar var.");
        return RedirectToAction(nameof(Templates));
    }

    [HttpGet("sablonlar/yeni")]
    public async Task<IActionResult> NewTemplate()
    {
        return View("Template", new MeetingTemplateEditViewModel { People = await _meetings.GetPanelPeopleAsync() });
    }

    [HttpGet("sablonlar/{id:int}")]
    public async Task<IActionResult> Template(int id)
    {
        var template = await _meetings.GetTemplateAsync(id);

        if (template is null)
        {
            return NotFound();
        }

        return View(new MeetingTemplateEditViewModel
        {
            Id = id,
            Form = MeetingTemplateFormModel.FromDto(template),
            People = await _meetings.GetPanelPeopleAsync()
        });
    }

    [HttpPost("sablonlar/yeni")]
    public Task<IActionResult> NewTemplate([Bind(Prefix = "Form")] MeetingTemplateFormModel form) => SaveTemplate(null, form);

    [HttpPost("sablonlar/{id:int}")]
    public Task<IActionResult> Template(int id, [Bind(Prefix = "Form")] MeetingTemplateFormModel form) => SaveTemplate(id, form);

    private async Task<IActionResult> SaveTemplate(int? id, MeetingTemplateFormModel form)
    {
        if (ModelState.IsValid)
        {
            var result = await _meetings.SaveTemplateAsync(id, form.ToDto());

            if (result.Succeeded)
            {
                Flash($"“{form.Name!.Trim()}” şablonu kaydedildi.");
                return RedirectToAction(nameof(Templates));
            }

            AddModelErrors(result.Errors);
        }

        return View("Template", new MeetingTemplateEditViewModel { Id = id, Form = form, People = await _meetings.GetPanelPeopleAsync() });
    }

    [HttpPost("sablonlar/{id:int}/sil")]
    public async Task<IActionResult> DeleteTemplate(int id)
    {
        var result = await _meetings.DeleteTemplateAsync(id);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return RedirectToAction(nameof(Templates));
    }
}
