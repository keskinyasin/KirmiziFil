namespace KirmiziFil.Dto;

/// <summary>Admin paneli istatistik ekranı.</summary>
public class AnalyticsReportDto
{
    public int Days { get; set; }
    public DateTime From { get; set; }

    public int PageViews { get; set; }

    /// <summary>Tekil ziyaret: aynı kişi aynı gün bir kez sayılır.</summary>
    public int Visitors { get; set; }

    public int BlogReads { get; set; }
    public int Clicks { get; set; }

    public List<DailyTrafficDto> Daily { get; set; } = new();
    public List<RankedItemDto> TopPages { get; set; } = new();
    public List<RankedItemDto> TopPosts { get; set; } = new();
    public List<RankedItemDto> Sources { get; set; } = new();
    public List<RankedItemDto> Devices { get; set; } = new();
    public List<RankedItemDto> ClickItems { get; set; } = new();

    public SiteTotalsDto Totals { get; set; } = new();
}

public class DailyTrafficDto
{
    public DateTime Date { get; set; }
    public int PageViews { get; set; }
    public int Visitors { get; set; }
}

public class RankedItemDto
{
    /// <summary>Gösterilecek ad (sayfa adı, yazı başlığı, kaynak, buton adı…).</summary>
    public string Label { get; set; } = "";

    /// <summary>İkincil bilgi, örn. sayfa yolu.</summary>
    public string? Detail { get; set; }

    public int Count { get; set; }
    public int Visitors { get; set; }
}

public class SiteTotalsDto
{
    public int NewsletterTotal { get; set; }
    public int NewsletterNew { get; set; }
    public int WorkshopConfirmed { get; set; }
    public int WorkshopWaitlisted { get; set; }
    public int EventConfirmed { get; set; }
    public int EventWaitlisted { get; set; }
    public int RepairRequests { get; set; }
}
