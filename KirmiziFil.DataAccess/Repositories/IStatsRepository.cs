using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

/// <summary>Bir kayıt (atölye/kurs/etkinlik) — istatistik için yalın satır.</summary>
public sealed record RegistrationRow(
    bool IsEvent,
    bool IsCourse,
    int ActivityId,
    RegistrationStatus Status,
    DateTime CreatedAt,
    DateTime? StatusChangedAt,
    string? CancelledBy,
    bool? Attended);

/// <summary>Bir atölye/kurs/etkinlik ve kayıt sayıları.</summary>
public sealed record ActivityRow(
    bool IsEvent,
    bool IsCourse,
    int Id,
    string Title,
    DateTime Start,
    DateTime End,
    int SessionCount,
    int? Capacity,
    int? MinParticipants,
    bool IsPublished,
    DateTime? CancelledAt,
    bool HasRegistration,
    bool CertificateEnabled,
    int Confirmed,
    int Waitlisted,
    int Cancelled,
    int AttendedYes,
    int AttendedNo);

/// <summary>İstatistik sayfası: kayıtlar, buluşmalar, topluluk.</summary>
public interface IStatsRepository
{
    /// <summary>[from, to) aralığında yapılan kayıtlar.</summary>
    Task<List<RegistrationRow>> GetRegistrationsCreatedAsync(DateTime from, DateTime to);

    /// <summary>[from, to) aralığında iptal edilen kayıtlar.</summary>
    Task<List<RegistrationRow>> GetRegistrationsCancelledAsync(DateTime from, DateTime to);

    /// <summary>Başlangıcı [from, to) aralığında olan yayındaki ya da iptal edilmiş atölye/kurs/etkinlikler.</summary>
    Task<List<ActivityRow>> GetActivitiesAsync(DateTime from, DateTime to);

    /// <summary>Oturumu [from, to) aralığında olan kurs derslerindeki yoklama: (geldi, gelmedi).</summary>
    Task<(int Present, int Absent)> GetCourseAttendanceAsync(DateTime from, DateTime to);

    Task<List<(SuggestionTopic Topic, SuggestionStatus Status)>> GetSuggestionsAsync(DateTime from, DateTime to);

    Task<int> CountUnreadSuggestionsAsync();

    Task<List<(string Category, RepairRequestStatus Status)>> GetRepairRequestsAsync(DateTime from, DateTime to);

    Task<(int Total, int New)> GetNewsletterAsync(DateTime from, DateTime to);

    /// <summary>Gönderilen hatırlatmalar, kanala göre (Push, Email, None).</summary>
    Task<Dictionary<string, int>> GetReminderChannelsAsync(DateTime from, DateTime to);
}
