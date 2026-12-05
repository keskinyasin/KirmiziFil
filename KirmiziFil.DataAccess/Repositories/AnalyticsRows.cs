namespace KirmiziFil.DataAccess.Repositories;

// İstatistik sorgularının ham sonuçları. Business katmanı bunları DTO'lara çevirir.

public sealed record DailyTrafficRow(DateTime Date, int PageViews, int Visitors);

public sealed record CountRow(string Key, int Count, int Visitors);

public sealed record SiteTotalsRow(
    int NewsletterTotal,
    int NewsletterNew,
    int WorkshopConfirmed,
    int WorkshopWaitlisted,
    int EventConfirmed,
    int EventWaitlisted,
    int RepairRequests);
