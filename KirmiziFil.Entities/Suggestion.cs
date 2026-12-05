namespace KirmiziFil.Entities;

/// <summary>Ziyaretçilerin "Dilek ve Öneriler" formundan gönderdiği mesaj. Yalnızca panelde görünür.</summary>
public class Suggestion : BaseEntity
{
    /// <summary>İsteğe bağlı; boşsa anonim.</summary>
    public string? Name { get; set; }

    /// <summary>İsteğe bağlı; yalnızca cevap istenirse.</summary>
    public string? Email { get; set; }

    public SuggestionTopic Topic { get; set; }

    public string Message { get; set; } = "";

    public SuggestionStatus Status { get; set; } = SuggestionStatus.New;

    /// <summary>Panel kullanıcılarının kendi aralarındaki not; gönderene gösterilmez.</summary>
    public string? AdminNote { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime ConsentGivenAt { get; set; }
}

public enum SuggestionTopic
{
    General,
    Workshop,
    Event,
    Repair,
    Cafe,
    SecondHand,
    Other
}

public enum SuggestionStatus
{
    New,
    Read,
    Answered,
    Archived
}
