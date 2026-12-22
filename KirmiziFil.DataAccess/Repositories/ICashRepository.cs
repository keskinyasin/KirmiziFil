using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface ICashRepository
{
    // ---- Dönemler

    /// <summary>Tüm dönemler, eskiden yeniye (paylarla birlikte).</summary>
    Task<List<CashPeriod>> GetPeriodsAsync();

    Task<CashPeriod?> GetPeriodAsync(int id);

    /// <summary>Tarihi kapsayan dönem.</summary>
    Task<CashPeriod?> GetPeriodForDateAsync(DateTime date);

    /// <summary>Tarihten önce biten en son dönem.</summary>
    Task<CashPeriod?> GetPreviousPeriodAsync(DateTime start);

    /// <summary>Tarihten sonra başlayan ilk dönem.</summary>
    Task<CashPeriod?> GetNextPeriodAsync(DateTime end);

    Task<bool> AnyPeriodOverlapsAsync(DateTime start, DateTime end);

    void Add(CashPeriod period);

    // ---- Kayıtlar

    /// <summary>Tarih aralığındaki kayıtlar (kategoriyle), tarihe ve eklenme sırasına göre.</summary>
    Task<List<CashEntry>> GetEntriesAsync(DateTime from, DateTime to);

    /// <summary>Değiştirmek için (izlenen) kayıtlar: Google tablo eşitlemesi.</summary>
    Task<List<CashEntry>> GetEntriesForUpdateAsync(DateTime from, DateTime to);

    /// <summary>Bu numaralı kayıt var mı (hangi dönemde olursa olsun)?</summary>
    Task<bool> EntryExistsAsync(int id);

    Task<CashEntry?> GetEntryAsync(int id);

    Task<int> CountEntriesAsync(DateTime from, DateTime to);

    /// <summary>Hızlı ekleme için son kullanılan açıklamalar (en sık kullanılan önce).</summary>
    Task<List<string>> GetRecentDescriptionsAsync(int take);

    void Add(CashEntry entry);

    void AddRange(IEnumerable<CashEntry> entries);

    void Remove(CashEntry entry);

    // ---- Kategoriler, paylar, ayarlar

    Task<List<CashCategory>> GetCategoriesAsync();

    void Add(CashCategory category);

    Task<List<CashShareholder>> GetShareholdersAsync();

    void Add(CashShareholder shareholder);

    void Remove(CashShareholder shareholder);

    void RemoveShares(IEnumerable<CashPeriodShare> shares);

    Task<CashSettings> GetSettingsAsync();

    // ---- Geçmiş

    void Add(CashLog log);

    Task<List<CashLog>> GetLogsAsync(int? periodId, int take);

    Task<Dictionary<int, string>> GetUserNamesAsync(IEnumerable<int> userIds);

    Task SaveAsync();
}
