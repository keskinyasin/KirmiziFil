using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

/// <summary>Takvim: tarih aralığındaki atölye, kurs ve etkinlikler.</summary>
public interface ICalendarRepository
{
    /// <summary>Bir oturumu [from, to) aralığında olan atölye/kurslar (tüm oturumlarıyla).</summary>
    Task<List<Workshop>> GetWorkshopsAsync(DateTime from, DateTime to, bool publishedOnly);

    /// <summary>[from, to) aralığında başlayan etkinlikler.</summary>
    Task<List<Event>> GetEventsAsync(DateTime from, DateTime to, bool publishedOnly);
}
