using KirmiziFil.Entities;

namespace KirmiziFil.Business.Content;

/// <summary>Asgari katılımcı kuralı: karar zamanı ve kararın gerekip gerekmediği.</summary>
public static class ActivityRules
{
    public const int DefaultDecisionHours = 24;

    public static DateTime? DecisionAt(IActivity activity, DateTime? startsAt)
    {
        return activity.MinParticipants is null || startsAt is null
            ? null
            : startsAt.Value.AddHours(-(activity.DecisionHoursBefore ?? DefaultDecisionHours));
    }

    /// <summary>
    /// Karar zamanı geldi, buluşma henüz başlamadı, iptal ya da "yine de yap" denmedi
    /// ve onaylı kayıt asgari sayının altında.
    /// </summary>
    public static bool NeedsDecision(IActivity activity, DateTime? startsAt, int confirmed, DateTime now)
    {
        var decisionAt = DecisionAt(activity, startsAt);

        return decisionAt is not null
            && activity.CancelledAt is null
            && activity.GoAheadAt is null
            && startsAt > now
            && now >= decisionAt
            && confirmed < activity.MinParticipants;
    }
}
