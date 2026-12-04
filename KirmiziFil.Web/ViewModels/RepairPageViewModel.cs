using Microsoft.AspNetCore.Mvc.Rendering;

namespace KirmiziFil.Web.ViewModels;

public class RepairPageViewModel
{
    public PageHeroViewModel Hero { get; set; } = new();

    public List<BlogPostItem> Stories { get; set; } = new();

    public EventsViewModel Events { get; set; } = new();

    public RepairRequestFormModel Form { get; set; } = new();

    public List<SelectListItem> CategoryOptions { get; set; } = new();

    public List<SelectListItem> EventOptions { get; set; } = new();

    public bool SubmitSucceeded { get; set; }
}
