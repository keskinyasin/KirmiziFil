namespace KirmiziFil.Entities;

public static class EventCategories
{
    /// <summary>Tamir buluşmaları (eski adı "Repair"); Tamir sayfasında da listelenir.</summary>
    public const string Repair = "Tamir";

    /// <summary>Vegan Food (eski adı "Kafe").</summary>
    public const string Kafe = "Vegan Food";

    /// <summary>Takas günleri; İkinci El sayfasında da listelenir.</summary>
    public const string Swap = "Takas";

    /// <summary>İkinci el pazarı; İkinci El sayfasında da listelenir.</summary>
    public const string SecondHand = "İkinci El";

    /// <summary>Tamir kategorisi mi? Eski "Repair" yazımını da tanır.</summary>
    public static bool IsRepair(string? category) =>
        !string.IsNullOrWhiteSpace(category)
        && (category.Contains("tamir", StringComparison.OrdinalIgnoreCase) || category.Contains("repair", StringComparison.OrdinalIgnoreCase));
}
