using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>Ziyaretçilerden gelen dilek ve öneriler.</summary>
[RequirePermission(EditorPermissions.Suggestions)]
[Route("admin/oneriler")]
public class SuggestionsController : AdminControllerBase
{
    private readonly ISuggestionService _suggestions;

    public SuggestionsController(ISuggestionService suggestions)
    {
        _suggestions = suggestions;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(SuggestionStatus? durum, int sayfa = 1)
    {
        return View(new SuggestionListViewModel
        {
            Status = durum,
            Result = await _suggestions.GetPageAsync(durum, sayfa),
            Counts = await _suggestions.CountByStatusAsync()
        });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var suggestion = await _suggestions.OpenAsync(id);

        if (suggestion is null)
        {
            return NotFound();
        }

        return View(new SuggestionDetailViewModel
        {
            Suggestion = suggestion,
            Status = suggestion.Status,
            AdminNote = suggestion.AdminNote
        });
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> Detail(int id, SuggestionDetailViewModel form)
    {
        if (form.AdminNote?.Length > 1000)
        {
            Flash("Not en fazla 1000 karakter olabilir.", isError: true);
            return RedirectToAction(nameof(Detail), new { id });
        }

        var updated = await _suggestions.UpdateAsync(id, new SuggestionUpdateDto
        {
            Status = form.Status,
            AdminNote = form.AdminNote
        });

        if (!updated)
        {
            return NotFound();
        }

        Flash("Kaydedildi.");
        return form.Status == SuggestionStatus.Archived
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Detail), new { id });
    }
}
