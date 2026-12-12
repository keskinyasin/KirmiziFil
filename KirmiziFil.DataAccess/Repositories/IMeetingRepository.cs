using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

/// <summary>Raporun bağlanabileceği atölye/kurs ya da etkinlik.</summary>
public sealed record MeetingActivityOption(bool IsEvent, int Id, string Title, DateTime Start, bool IsCourse);

/// <summary>Kararlar listesi için süzgeç.</summary>
public enum DecisionFilter
{
    /// <summary>Bekliyor/Sürüyor ve son tarihi geçmiş ya da tarihsiz ve eski.</summary>
    Unclear,

    /// <summary>Bekliyor ya da Sürüyor.</summary>
    Open,

    Done,

    NotDone,

    All
}

public interface IMeetingRepository
{
    /// <summary>En yeni önce; kind/year null ise tümü.</summary>
    Task<(List<Meeting> Items, int Total)> GetPageAsync(MeetingKind? kind, int? year, string? search, int skip, int take);

    /// <summary>Toplantı olan yıllar, yeniden eskiye.</summary>
    Task<List<int>> GetYearsAsync();

    /// <summary>Katılımcı ve kararlarıyla.</summary>
    Task<Meeting?> GetAsync(int id);

    /// <summary>Takvim için: aralıktaki toplantılar.</summary>
    Task<List<Meeting>> GetBetweenAsync(DateTime from, DateTime to);

    /// <param name="unclearBefore">Tarihsiz kararlar bu tarihten önceki toplantılardaysa "belli değil" sayılır.</param>
    Task<(List<MeetingDecision> Items, int Total)> GetDecisionsAsync(DecisionFilter filter, int? year, DateTime unclearBefore, int skip, int take);

    Task<int> CountUnclearAsync(DateTime unclearBefore);

    /// <summary>Hatırlatma gönderilecek kararlar: belli değil ve son hatırlatma remindedBefore'dan önce (ya da hiç).</summary>
    Task<List<MeetingDecision>> GetDueForReminderAsync(DateTime unclearBefore, DateTime remindedBefore);

    Task<MeetingDecision?> GetDecisionAsync(int id);

    Task<List<MeetingTemplate>> GetTemplatesAsync();

    Task<MeetingTemplate?> GetTemplateAsync(int id);

    /// <summary>Rapor için seçilebilecek atölye/kurs ve etkinlikler.</summary>
    Task<List<MeetingActivityOption>> GetActivityOptionsAsync(DateTime from, DateTime to);

    /// <summary>Onaylı kayıt ve yoklamada gelen sayısı (yoklama yoksa Attended boş).</summary>
    Task<(int Registered, int? Attended, string Title, DateTime? Start, string? Location)?> GetActivityCountsAsync(bool isEvent, int id);

    void Add(Meeting meeting);

    void Add(MeetingTemplate template);

    void Remove(Meeting meeting);

    void Remove(MeetingTemplate template);

    void RemoveRange(IEnumerable<MeetingParticipant> participants);

    void RemoveRange(IEnumerable<MeetingDecision> decisions);

    Task SaveAsync();
}
