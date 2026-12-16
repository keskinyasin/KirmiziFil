namespace KirmiziFil.Web.ViewModels;

public class HomeViewModel
{
    public HeroViewModel Hero { get; set; } = new();
    public EventsViewModel Events { get; set; } = new();
    public EventsViewModel Workshops { get; set; } = new();
    public EventsViewModel Courses { get; set; } = new();
    public LatestPostsViewModel LatestPosts { get; set; } = new();
    public CommunityCtaViewModel CommunityCta { get; set; } = new();

}
