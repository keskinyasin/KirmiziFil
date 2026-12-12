using KirmiziFil.Entities;

namespace KirmiziFil.Web.Helpers;

/// <summary>Dilek ve öneri konularının ve durumlarının Türkçe adları.</summary>
public static class SuggestionLabels
{
    public static readonly IReadOnlyList<SuggestionTopic> Topics = Enum.GetValues<SuggestionTopic>();

    public static readonly IReadOnlyList<SuggestionStatus> Statuses = Enum.GetValues<SuggestionStatus>();

    public static string Topic(SuggestionTopic topic) => topic switch
    {
        SuggestionTopic.General => "Genel",
        SuggestionTopic.Workshop => "Atölye önerisi",
        SuggestionTopic.Event => "Etkinlik önerisi",
        SuggestionTopic.Repair => "Tamir",
        SuggestionTopic.Cafe => "Vegan Food",
        SuggestionTopic.SecondHand => "İkinci El",
        SuggestionTopic.Other => "Diğer",
        _ => topic.ToString()
    };

    public static string Status(SuggestionStatus status) => status switch
    {
        SuggestionStatus.New => "Yeni",
        SuggestionStatus.Read => "Okundu",
        SuggestionStatus.Answered => "Cevaplandı",
        SuggestionStatus.Archived => "Arşiv",
        _ => status.ToString()
    };
}
