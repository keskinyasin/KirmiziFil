namespace KirmiziFil.Web.Areas.Admin.Models;

public class DashboardViewModel
{
    public int TextCount { get; set; }
    public int CustomizedTextCount { get; set; }
    public int VisitorsToday { get; set; }
    public int VisitorsWeek { get; set; }
    public int BlogReadsWeek { get; set; }
    public int NewSuggestions { get; set; }
    public int PendingPosts { get; set; }
    public int PendingWorkshops { get; set; }
    public int PendingEvents { get; set; }

    /// <summary>Blog, atölye, etkinlik ve paylaşımlarda onay bekleyen toplam.</summary>
    public int PendingReviews { get; set; }

    /// <summary>Asgari katılımcıya ulaşılmamış, karar bekleyenler.</summary>
    public IReadOnlyList<KirmiziFil.Dto.ActivityDecisionDto> Decisions { get; set; } = Array.Empty<KirmiziFil.Dto.ActivityDecisionDto>();
}
