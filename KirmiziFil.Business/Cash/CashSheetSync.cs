using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using Google;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Google.Apis.Util;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KirmiziFil.Business.Cash;

/// <summary>
/// Google E-Tablolar bağlantısı. User Secrets (geliştirme) ya da ortam değişkeni (sunucu):
/// GoogleSheets:SpreadsheetId (tablonun adresi ya da kimliği) ve
/// GoogleSheets:ServiceAccountKeyPath (hizmet hesabı JSON dosyasının yolu) ya da GoogleSheets:ServiceAccountJson (dosyanın içeriği).
/// Anahtar depoya yazılmaz.
/// </summary>
public class GoogleSheetsOptions
{
    public string? SpreadsheetId { get; set; }
    public string? ServiceAccountKeyPath { get; set; }
    public string? ServiceAccountJson { get; set; }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(SpreadsheetIdValue)
        && (!string.IsNullOrWhiteSpace(ServiceAccountJson) || !string.IsNullOrWhiteSpace(ServiceAccountKeyPath));

    /// <summary>Tam adres yapıştırılmışsa içinden kimliği çıkarır.</summary>
    public string? SpreadsheetIdValue
    {
        get
        {
            var value = (SpreadsheetId ?? "").Trim();
            var match = Regex.Match(value, @"/d/([A-Za-z0-9_-]+)");
            return match.Success ? match.Groups[1].Value : value.Length == 0 ? null : value;
        }
    }
}

/// <summary>Son eşitlemenin durumu (kasa sayfasında gösterilir).</summary>
public sealed class CashSheetStatus
{
    private readonly object _lock = new();

    public DateTime? LastSuccessAt { get; private set; }
    public string? LastError { get; private set; }
    public DateTime? LastErrorAt { get; private set; }
    public bool IsBusy { get; private set; }

    public void Start()
    {
        lock (_lock) IsBusy = true;
    }

    public void Success()
    {
        lock (_lock)
        {
            IsBusy = false;
            LastSuccessAt = DateTime.Now;
            LastError = null;
            LastErrorAt = null;
        }
    }

    public void Fail(string message, bool final)
    {
        lock (_lock)
        {
            IsBusy = !final;
            LastError = message;
            LastErrorAt = DateTime.Now;
        }
    }
}

/// <summary>Kaydedilen kasa değişikliklerini Google tabloya gönderilmek üzere sıraya alır (kaydetmeyi bekletmez).</summary>
public interface ICashSheetQueue
{
    bool IsEnabled { get; }

    /// <summary>Bu tarihin dönemi tabloda güncellensin.</summary>
    void Enqueue(DateTime date);

    /// <summary>Bütün dönemler yeniden gönderilsin.</summary>
    void EnqueueAll();
}

public sealed class CashSheetQueue : ICashSheetQueue
{
    private readonly Channel<DateTime?> _channel = Channel.CreateUnbounded<DateTime?>();
    private readonly GoogleSheetsOptions _options;

    public CashSheetQueue(IOptions<GoogleSheetsOptions> options)
    {
        _options = options.Value;
    }

    public bool IsEnabled => _options.IsConfigured;

    internal ChannelReader<DateTime?> Reader => _channel.Reader;

    public void Enqueue(DateTime date)
    {
        if (IsEnabled)
        {
            _channel.Writer.TryWrite(date.Date);
        }
    }

    public void EnqueueAll()
    {
        if (IsEnabled)
        {
            _channel.Writer.TryWrite(null);
        }
    }
}

/// <summary>Sıradaki dönemleri arka planda tabloya yazar; Google cevap vermezse birkaç kez yeniden dener.</summary>
public sealed class CashSheetWorker : BackgroundService
{
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(60), TimeSpan.FromMinutes(5)];

    private readonly CashSheetQueue _queue;
    private readonly CashSheetStatus _status;
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<CashSheetWorker> _logger;

    public CashSheetWorker(CashSheetQueue queue, CashSheetStatus status, IServiceScopeFactory scopes, ILogger<CashSheetWorker> logger)
    {
        _queue = queue;
        _status = status;
        _scopes = scopes;
        _logger = logger;
    }

    /// <summary>Tablodaki değişiklikler bu aralıkla panele alınır (yakın dönemler).</summary>
    public static readonly TimeSpan PullInterval = TimeSpan.FromMinutes(3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_queue.IsEnabled)
        {
            return;
        }

        try
        {
            // Uygulama açılınca hemen bir kez tablodan al
            var nextPull = DateTime.UtcNow.AddSeconds(20);
            Task<bool>? waiting = null;

            while (!stoppingToken.IsCancellationRequested)
            {
                waiting ??= _queue.Reader.WaitToReadAsync(stoppingToken).AsTask();
                var delay = nextPull - DateTime.UtcNow;

                if (delay > TimeSpan.Zero)
                {
                    await Task.WhenAny(waiting, Task.Delay(delay, stoppingToken));
                }

                var dates = new HashSet<DateTime>();
                var all = false;
                var queued = false;

                if (waiting.IsCompleted)
                {
                    if (!await waiting)
                    {
                        return;
                    }

                    waiting = null;

                    // Peş peşe kayıtlar tek seferde gönderilsin
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

                    while (_queue.Reader.TryRead(out var date))
                    {
                        queued = true;
                        if (date is DateTime d) dates.Add(d);
                        else all = true;
                    }
                }

                var periodic = DateTime.UtcNow >= nextPull;

                if (!queued && !periodic)
                {
                    continue;
                }

                if (periodic)
                {
                    nextPull = DateTime.UtcNow.Add(PullInterval);
                }

                await RunAsync(sync => queued
                    ? sync.SyncAsync(all ? null : dates, stoppingToken)
                    : sync.SyncRecentAsync(stoppingToken), stoppingToken, quiet: !queued);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // uygulama kapanıyor
        }
    }

    /// <param name="quiet">Düzenli kontrolde "gönderiliyor…" gösterilmez; yalnız hata ya da başarı yazılır.</param>
    private async Task RunAsync(Func<ICashSheetSync, Task> work, CancellationToken stoppingToken, bool quiet)
    {
        if (!quiet)
        {
            _status.Start();
        }

        for (var attempt = 0; ; attempt++)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                await work(scope.ServiceProvider.GetRequiredService<ICashSheetSync>());
                _status.Success();
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                var final = attempt >= RetryDelays.Length || quiet;
                _logger.LogWarning(ex, "Kasa Google tabloyla eşitlenemedi (deneme {Attempt}).", attempt + 1);
                _status.Fail(CashSheetSync.Friendly(ex), final);

                if (final)
                {
                    return;
                }

                await Task.Delay(RetryDelays[attempt], stoppingToken);
            }
        }
    }
}

public interface ICashSheetSync
{
    /// <summary>dates null ise bütün dönemler; değilse bu tarihlerin dönemleri. Önce tablodaki değişiklikler alınır, sonra yazılır.</summary>
    Task SyncAsync(IReadOnlyCollection<DateTime>? dates, CancellationToken cancellationToken);

    /// <summary>Düzenli kontrol: yakın dönemler (son 5 hafta ve bu hafta).</summary>
    Task SyncRecentAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Kasa ↔ Google E-Tablolar (iki yönlü). Her dönem tablodaki kendi sayfasındadır: başlıktaki tarih aralığıyla
/// ("… | 2 - 8 Kasım 2026") bulunur; yalnızca Tarih/Açıklama/Gelir/Bahşiş/Gider sütunlarına dokunulur, sağdaki özet ve
/// formüller tablonun kendisinde kalır. Sayfa yoksa önceki haftanın sayfası kopyalanır, açılışı önceki sayfanın devrine
/// bağlanır ve "Özet" sayfasına satır eklenir (tek istekte; yarım kalmaz).
/// <para>
/// Eşitleme: her satırın Tarih hücresinin notunda kaydın numarası ("kf#123") durur. Tablodan önce okunur:
/// tabloda değişen satır kayda, tabloya yeni yazılan satır yeni kayda dönüşür, tablodan silinen satırın kaydı silinir.
/// Aynı kayıt hem panelde hem tabloda değiştiyse panel geçerlidir. Kapatılan dönemde tablodaki değişiklik alınmaz.
/// Sonra dönem tabloya yeniden yazılır (değişiklik yoksa yazılmaz).
/// </para>
/// </summary>
public sealed partial class CashSheetSync : ICashSheetSync
{
    private static readonly CultureInfo Turkish = new("tr-TR");
    private static readonly string[] Months =
        ["ocak", "şubat", "mart", "nisan", "mayıs", "haziran", "temmuz", "ağustos", "eylül", "ekim", "kasım", "aralık"];

    /// <summary>Tablodan gelen değişikliklerde kişi yok.</summary>
    private const int SheetUser = 0;

    private readonly ICashRepository _cash;
    private readonly ICashSheetQueue _queue;
    private readonly GoogleSheetsOptions _options;

    public CashSheetSync(ICashRepository cash, ICashSheetQueue queue, IOptions<GoogleSheetsOptions> options)
    {
        _cash = cash;
        _queue = queue;
        _options = options.Value;
    }

    public Task SyncAsync(IReadOnlyCollection<DateTime>? dates, CancellationToken cancellationToken) =>
        RunAsync((start, end) => dates is null || dates.Any(d => d >= start && d <= end), cancellationToken);

    public Task SyncRecentAsync(CancellationToken cancellationToken)
    {
        var from = DateTime.Today.AddDays(-35);
        return RunAsync((start, end) => end >= from && start <= DateTime.Today.AddDays(7), cancellationToken);
    }

    private async Task RunAsync(Func<DateTime, DateTime, bool> wanted, CancellationToken ct)
    {
        if (!_options.IsConfigured)
        {
            return;
        }

        using var service = CreateService();
        var id = _options.SpreadsheetIdValue!;
        var book = await ReadAsync(service, id, ct);

        // Tabloda olup panelde olmayan hafta (sayfayı elle kopyaladıysan): dönemi oluştur
        foreach (var tab in book.Tabs.Where(t => wanted(t.Start, t.End)))
        {
            if (await _cash.GetPeriodForDateAsync(tab.Start) is null && !await _cash.AnyPeriodOverlapsAsync(tab.Start, tab.End))
            {
                var settings = await _cash.GetSettingsAsync();
                _cash.Add(new CashPeriod { StartDate = tab.Start, EndDate = tab.End, CarryOver = settings.DefaultCarryOver });
                await _cash.SaveAsync();
            }
        }

        var periods = (await _cash.GetPeriodsAsync()).Where(p => wanted(p.StartDate, p.EndDate)).OrderBy(p => p.StartDate).ToList();

        foreach (var period in periods)
        {
            var tab = book.Tabs.FirstOrDefault(t => t.Start == period.StartDate && t.End == period.EndDate);
            List<SheetRow>? rows = null;
            var keepSheet = false;

            if (tab is not null)
            {
                (rows, keepSheet) = await PullAsync(service, id, tab, period, ct);
            }

            var entries = await _cash.GetEntriesForUpdateAsync(period.StartDate, period.EndDate);

            // Boş dönem için yeni sayfa açılmaz; yarım yazılmış satır varsa (tarih ya da tutar eksik) tabloya dokunulmaz
            if ((tab is null && entries.Count == 0) || keepSheet)
            {
                continue;
            }

            var created = await PushAsync(service, id, period, entries, rows, ct);

            if (created)
            {
                book = await ReadAsync(service, id, ct);
            }
        }
    }

    // ---------------- Tablodan panele ----------------

    /// <summary>Tablodaki bir satır (veri alanı).</summary>
    private sealed record SheetRow(int Row, int? Id, DateTime? Date, string Description, CashEntryType? Type, decimal Amount, bool IsEmpty)
    {
        public bool IsComplete => Date is not null && Type is not null && Amount > 0;
    }

    /// <returns>Tablodaki satırlar ve tabloya yazılmasın mı (yarım satır var).</returns>
    private async Task<(List<SheetRow> Rows, bool KeepSheet)> PullAsync(SheetsService service, string id, Tab tab, CashPeriod period, CancellationToken ct)
    {
        var rows = await ReadRowsAsync(service, id, tab, ct);
        var incomplete = rows.Any(r => !r.IsEmpty && !r.IsComplete);

        // Kapatılan dönem: tablodaki değişiklik alınmaz (yalnızca yönetici panelden değiştirir); tablo panele göre yazılır
        if (period.IsClosed)
        {
            return (rows, false);
        }

        var entries = await _cash.GetEntriesForUpdateAsync(period.StartDate, period.EndDate);
        var byId = entries.ToDictionary(e => e.Id);
        var seen = new HashSet<int>();
        var fresh = new List<SheetRow>();
        var changed = false;

        foreach (var row in rows.Where(r => r.IsComplete))
        {
            if (row.Id is int rid && byId.TryGetValue(rid, out var entry) && seen.Add(rid))
            {
                var rowHash = Hash(row.Date!.Value, row.Type!.Value, row.Amount, row.Description);
                var entryHash = Hash(entry);

                if (entry.SheetHash is null)
                {
                    // İlk eşitleme: aynıysa bağla; farklıysa panel geçerli (tabloya yazılır)
                    if (rowHash == entryHash)
                    {
                        entry.SheetHash = rowHash;
                        changed = true;
                    }
                }
                else if (rowHash != entry.SheetHash && entryHash == entry.SheetHash)
                {
                    // Yalnız tabloda değişti: kayda al
                    var before = CashService.Describe(entry.Type, entry.Amount, entry.Description, entry.Date);
                    Apply(entry, row);
                    entry.SheetHash = rowHash;
                    entry.UpdatedByUserId = SheetUser;
                    entry.UpdatedAt = DateTime.Now;
                    Log(entry.Id, period.Id, "değiştirdi",
                        $"Google tablodan: {before} → {CashService.Describe(entry.Type, entry.Amount, entry.Description, entry.Date)}");
                    changed = true;

                    if (entry.Date < period.StartDate || entry.Date > period.EndDate)
                    {
                        _queue.Enqueue(entry.Date);
                    }
                }

                continue;
            }

            // Numarası başka bir kayda ait (panelde başka haftaya taşınmış ya da silinmiş): panel geçerli, satır kalkar
            if (row.Id is int other && !byId.ContainsKey(other) && await _cash.EntryExistsAsync(other))
            {
                continue;
            }

            if (row.Id is int gone && !byId.ContainsKey(gone))
            {
                // Panelde silinmiş kaydın satırı: tabloya yeniden yazılırken kalkar
                continue;
            }

            fresh.Add(row);
        }

        // Numarasız satırlar: aynı bilgideki, henüz eşitlenmemiş kayıtla eşleşir (ilk eşitleme); yoksa yeni kayıt
        foreach (var row in fresh)
        {
            var rowHash = Hash(row.Date!.Value, row.Type!.Value, row.Amount, row.Description);
            var match = entries.FirstOrDefault(e => !seen.Contains(e.Id) && e.SheetHash is null && Hash(e) == rowHash);

            if (match is not null)
            {
                seen.Add(match.Id);
                match.SheetHash = rowHash;
                changed = true;
                continue;
            }

            // İlk eşitlemede açıklaması tabloda düzeltilmiş satır: aynı gün, tür ve tutardaki tek kayıtla eşleşir, açıklama tablodan alınır
            var similar = entries.Where(e => !seen.Contains(e.Id) && e.Id > 0 && e.SheetHash is null
                && e.Date == row.Date && e.Type == row.Type && e.Amount == row.Amount).ToList();

            if (similar.Count == 1)
            {
                var entry = similar[0];
                seen.Add(entry.Id);
                var before = entry.Description;
                Apply(entry, row);
                entry.SheetHash = rowHash;
                entry.UpdatedByUserId = SheetUser;
                entry.UpdatedAt = DateTime.Now;
                Log(entry.Id, period.Id, "değiştirdi", $"Google tablodan: açıklama “{before}” → “{entry.Description}”");
                changed = true;
                continue;
            }

            var created = new CashEntry { CreatedByUserId = SheetUser, SheetHash = rowHash };
            Apply(created, row);
            _cash.Add(created);
            entries.Add(created);
            Log(null, period.Id, "ekledi", "Google tablodan: " + CashService.Describe(created.Type, created.Amount, created.Description, created.Date));
            changed = true;

            if (created.Date < period.StartDate || created.Date > period.EndDate)
            {
                _queue.Enqueue(created.Date);
            }
        }

        // Tablodan silinen satırlar: panelde o arada değişmediyse kayıt da silinir (yarım satır varken silme yapılmaz)
        if (!incomplete)
        {
            foreach (var entry in entries.Where(e => e.Id > 0 && e.SheetHash is not null && !seen.Contains(e.Id)).ToList())
            {
                if (Hash(entry) != entry.SheetHash)
                {
                    continue;
                }

                _cash.Remove(entry);
                Log(null, period.Id, "sildi", "Google tablodan: " + CashService.Describe(entry.Type, entry.Amount, entry.Description, entry.Date));
                changed = true;
            }
        }

        if (changed)
        {
            await _cash.SaveAsync();
        }

        return (rows, incomplete);
    }

    private static void Apply(CashEntry entry, SheetRow row)
    {
        var type = row.Type!.Value;

        // Tür değiştiyse kategori uymaz
        if (entry.Type != type || type == CashEntryType.Tip)
        {
            entry.CategoryId = null;
        }

        entry.Date = row.Date!.Value;
        entry.Type = type;
        entry.Amount = Math.Round(row.Amount, 2);
        entry.Description = Description(row.Description, type);
    }

    private static string Description(string text, CashEntryType type)
    {
        var value = (text ?? "").Trim();

        if (value.Length == 0)
        {
            value = CashFormat.TypeName(type);
        }

        return value.Length > 200 ? value[..200] : value;
    }

    private void Log(int? entryId, int periodId, string action, string summary) => _cash.Add(new CashLog
    {
        EntryId = entryId,
        PeriodId = periodId,
        UserId = SheetUser,
        Action = action,
        Summary = summary.Length > 400 ? summary[..400] : summary
    });

    /// <summary>Tarih, tür, tutar ve açıklamanın özeti (hangi tarafın değiştiğini anlamak için).</summary>
    private static string Hash(CashEntry e) => Hash(e.Date, e.Type, e.Amount, e.Description);

    private static string Hash(DateTime date, CashEntryType type, decimal amount, string description)
    {
        var text = $"{date:yyyy-MM-dd}|{(int)type}|{Math.Round(amount, 2).ToString("0.00", CultureInfo.InvariantCulture)}|{Description(description, type)}";
        return Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(text)));
    }

    [GeneratedRegex(@"kf#(?<id>\d+)")]
    private static partial Regex NoteId();

    /// <summary>Veri alanındaki satırları değerleri ve Tarih hücresinin notuyla okur.</summary>
    private static async Task<List<SheetRow>> ReadRowsAsync(SheetsService service, string id, Tab tab, CancellationToken ct)
    {
        var (first, last) = Columns(tab);
        var get = service.Spreadsheets.Get(id);
        get.Ranges = new Repeatable<string>(new[] { $"{Quote(tab.Title)}!{Column(first)}{tab.DataStart}:{Column(last)}{tab.DataEnd}" });
        get.IncludeGridData = true;
        get.Fields = "sheets(data(rowData(values(effectiveValue,formattedValue,note))))";
        var result = await get.ExecuteAsync(ct);

        var data = result.Sheets?.FirstOrDefault()?.Data?.FirstOrDefault()?.RowData ?? new List<RowData>();
        var rows = new List<SheetRow>();

        for (var i = 0; i < data.Count; i++)
        {
            var values = data[i]?.Values ?? new List<CellData>();
            CellData? Cell(int column) => column > 0 && column - first < values.Count ? values[column - first] : null;

            var dateCell = Cell(tab.DateCol);
            var description = Text(Cell(tab.DescCol));
            var date = ParseDate(dateCell);
            var income = Amount(Cell(tab.IncomeCol));
            var tip = Amount(Cell(tab.TipCol));
            var expense = Amount(Cell(tab.ExpenseCol));
            var noteId = NoteId().Match(dateCell?.Note ?? "") is { Success: true } m ? int.Parse(m.Groups["id"].Value) : (int?)null;

            CashEntryType? type = null;
            var amount = 0m;

            if (income > 0) { type = CashEntryType.Income; amount = income; }
            else if (tip > 0) { type = CashEntryType.Tip; amount = tip; }
            else if (expense > 0) { type = CashEntryType.Expense; amount = expense; }

            var empty = date is null && amount == 0 && description.Length == 0 && Text(dateCell).Length == 0;
            rows.Add(new SheetRow(tab.DataStart + i, noteId, date, description, type, amount, empty));
        }

        return rows;
    }

    private static string Text(CellData? cell) =>
        (cell?.EffectiveValue?.StringValue ?? cell?.FormattedValue ?? "").Trim();

    private static decimal Amount(CellData? cell)
    {
        if (cell?.EffectiveValue?.NumberValue is double number)
        {
            return Math.Round((decimal)number, 2);
        }

        return CashFormat.TryParseAmount(cell?.EffectiveValue?.StringValue ?? cell?.FormattedValue, out var value) ? value : 0m;
    }

    private static DateTime? ParseDate(CellData? cell)
    {
        if (cell?.EffectiveValue?.NumberValue is double serial && serial > 30000 && serial < 80000)
        {
            return DateTime.FromOADate(serial).Date;
        }

        var text = (cell?.EffectiveValue?.StringValue ?? cell?.FormattedValue ?? "").Trim();

        if (text.Length == 0)
        {
            return null;
        }

        string[] formats = ["yyyy-MM-dd", "dd.MM.yyyy", "d.M.yyyy", "dd/MM/yyyy", "d/M/yyyy", "dd.MM.yy", "d MMMM yyyy"];

        return DateTime.TryParseExact(text, formats, Turkish, DateTimeStyles.None, out var date) ? date.Date : null;
    }

    private static (int First, int Last) Columns(Tab tab)
    {
        var columns = new[] { tab.DateCol, tab.DescCol, tab.IncomeCol, tab.TipCol, tab.ExpenseCol }.Where(c => c > 0).ToList();
        return (columns.Min(), columns.Max());
    }

    // ---------------- Panelden tabloya ----------------

    /// <param name="sheetRows">Tablodaki satırlar (az önce okundu); aynıysa yeniden yazılmaz. Null: sayfa yok ya da okunmadı.</param>
    /// <returns>Yeni sayfa açıldı mı?</returns>
    private async Task<bool> PushAsync(SheetsService service, string id, CashPeriod period, List<CashEntry> entries,
        List<SheetRow>? sheetRows, CancellationToken ct)
    {
        var book = await ReadAsync(service, id, ct);
        var tab = book.Tabs.FirstOrDefault(t => t.Start == period.StartDate && t.End == period.EndDate);
        var created = false;

        if (tab is null)
        {
            await CreateTabAsync(service, id, book, period, ct);
            book = await ReadAsync(service, id, ct);
            tab = book.Tabs.FirstOrDefault(t => t.Start == period.StartDate && t.End == period.EndDate)
                ?? throw new InvalidOperationException("Yeni hafta sayfası oluşturuldu ama bulunamadı.");
            created = true;
            sheetRows = null;
        }

        var ordered = entries.OrderBy(e => e.Date).ThenBy(e => e.Id).ToList();

        // Tablo zaten aynıysa (aynı sırada aynı kayıtlar, numaralarıyla) yazma
        if (sheetRows is not null)
        {
            var current = sheetRows.Where(r => !r.IsEmpty).ToList();
            var same = current.Count == ordered.Count && current.Select((r, i) =>
                r.Id == ordered[i].Id && r.IsComplete &&
                Hash(r.Date!.Value, r.Type!.Value, r.Amount, r.Description) == Hash(ordered[i])).All(x => x);

            if (same)
            {
                await MarkSyncedAsync(ordered);
                return created;
            }
        }

        await SyncPeriodAsync(service, id, tab, ordered, ct);
        await MarkSyncedAsync(ordered);
        return created;
    }

    private async Task MarkSyncedAsync(List<CashEntry> entries)
    {
        var changed = false;

        foreach (var entry in entries)
        {
            var hash = Hash(entry);

            if (entry.SheetHash != hash)
            {
                entry.SheetHash = hash;
                changed = true;
            }
        }

        if (changed)
        {
            await _cash.SaveAsync();
        }
    }

    private async Task SyncPeriodAsync(SheetsService service, string id, Tab tab, List<CashEntry> entries, CancellationToken ct)
    {
        var rows = entries
            .Select(e => (e.Id, e.Date, e.Description, e.Type, e.Amount))
            .ToList();

        // Satır yetmezse veri alanının içine satır eklenir; toplam formülleri (SUM) kendiliğinden genişler
        var capacity = tab.DataEnd - tab.DataStart + 1;

        if (rows.Count > capacity)
        {
            var add = rows.Count - capacity + 10;
            await service.Spreadsheets.BatchUpdate(new BatchUpdateSpreadsheetRequest
            {
                Requests = new List<Request>
                {
                    new()
                    {
                        InsertDimension = new InsertDimensionRequest
                        {
                            Range = new DimensionRange { SheetId = tab.SheetId, Dimension = "ROWS", StartIndex = tab.DataEnd - 1, EndIndex = tab.DataEnd - 1 + add },
                            InheritFromBefore = true
                        }
                    }
                }
            }, id).ExecuteAsync(ct);

            tab.DataEnd += add;
        }

        var (first, last) = Columns(tab);
        var width = last - first + 1;
        var values = new List<IList<object>>();
        var notes = new List<RowData>();

        for (var r = tab.DataStart; r <= tab.DataEnd; r++)
        {
            var line = Enumerable.Repeat<object>("", width).ToArray();
            var index = r - tab.DataStart;
            string? note = null;

            if (index < rows.Count)
            {
                var (entryId, date, description, type, amount) = rows[index];
                Put(line, first, tab.DateCol, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                Put(line, first, tab.DescCol, SafeText(description));
                Put(line, first, type switch
                {
                    CashEntryType.Income => tab.IncomeCol,
                    CashEntryType.Tip => tab.TipCol,
                    _ => tab.ExpenseCol
                }, (double)amount);
                note = $"kf#{entryId} (panel kaydının numarası; silme)";
            }

            values.Add(line);
            notes.Add(new RowData { Values = new List<CellData> { new() { Note = note } } });
        }

        var range = $"{Quote(tab.Title)}!{Column(first)}{tab.DataStart}:{Column(last)}{tab.DataEnd}";
        var update = service.Spreadsheets.Values.Update(new ValueRange { Range = range, Values = values }, id, range);
        update.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;
        await update.ExecuteAsync(ct);

        // Kayıt numaraları Tarih hücresinin notunda (tablodaki değişiklik hangi kayda ait, anlaşılsın)
        await service.Spreadsheets.BatchUpdate(new BatchUpdateSpreadsheetRequest
        {
            Requests = new List<Request>
            {
                new()
                {
                    UpdateCells = new UpdateCellsRequest
                    {
                        Start = new GridCoordinate { SheetId = tab.SheetId, RowIndex = tab.DataStart - 1, ColumnIndex = tab.DateCol - 1 },
                        Rows = notes,
                        Fields = "note"
                    }
                }
            }
        }, id).ExecuteAsync(ct);
    }

    private static void Put(object[] line, int first, int column, object value)
    {
        if (column > 0)
        {
            line[column - first] = value;
        }
    }

    /// <summary>"=…" gibi başlayan açıklama formül sanılmasın.</summary>
    private static string SafeText(string text) =>
        text.Length > 0 && "=+-@".Contains(text[0]) ? "'" + text : text;

    // ---------------- Yeni hafta sayfası ----------------

    private static async Task CreateTabAsync(SheetsService service, string id, Workbook book, CashPeriod period, CancellationToken ct)
    {
        var source = book.Tabs.Where(t => t.Start < period.StartDate).OrderByDescending(t => t.Start).FirstOrDefault()
            ?? book.Tabs.OrderBy(t => t.Start).FirstOrDefault()
            ?? throw new InvalidOperationException("Tabloda kopyalanacak haftalık sayfa yok (Tarih, Açıklama, Gelir, Bahşiş, Gider başlıklı bir sayfa olmalı).");

        var name = SheetName(period.StartDate, period.EndDate);
        var titles = new HashSet<string>(book.AllTitles, StringComparer.OrdinalIgnoreCase);

        if (titles.Contains(name))
        {
            name += " " + period.StartDate.Year;
        }

        var newId = Random.Shared.Next(100_000_000, int.MaxValue);
        var label = Label(period.StartDate, period.EndDate);
        var prefix = source.TitleText is { } t && t.Contains('|') ? t[..t.LastIndexOf('|')].TrimEnd() + "  |  " : "Kafe Gelir-Gider Tablosu  |  ";

        var requests = new List<Request>
        {
            new() { DuplicateSheet = new DuplicateSheetRequest { SourceSheetId = source.SheetId, InsertSheetIndex = source.Index + 1, NewSheetId = newId, NewSheetName = name } },
            SetCell(newId, source.TitleRow, 1, prefix + label)
        };

        // Açılış = önceki sayfanın devri
        if (source.Opening is { } opening && source.Carry is { } carry && source.Start < period.StartDate)
        {
            requests.Add(SetCell(newId, opening.Row, opening.Col, $"={Quote(source.Title)}!{Column(carry.Col)}{carry.Row}"));
        }

        // Özet sayfasına satır (henüz yoksa)
        if (book.Summary is { } summary && !summary.Cells.Any(row => row.Any(c => c.Contains(Quote(name) + "!", StringComparison.Ordinal))))
        {
            var totalRow = summary.Cells.FindIndex(row => row.Count > 0 && row[0].Trim().Equals("TOPLAM", StringComparison.OrdinalIgnoreCase)) + 1;

            if (totalRow > 1)
            {
                var template = summary.Cells[totalRow - 2];

                requests.Add(new Request
                {
                    InsertDimension = new InsertDimensionRequest
                    {
                        Range = new DimensionRange { SheetId = summary.SheetId, Dimension = "ROWS", StartIndex = totalRow - 1, EndIndex = totalRow },
                        InheritFromBefore = true
                    }
                });

                requests.Add(SetCell(summary.SheetId, totalRow, 1, label));

                for (var c = 1; c < template.Count; c++)
                {
                    if (template[c].StartsWith('='))
                    {
                        requests.Add(SetCell(summary.SheetId, totalRow, c + 1, SheetRef().Replace(template[c], Quote(name) + "!")));
                    }
                }

                // TOPLAM satırı bir aşağı indi; SUM aralıkları yeni satırı da kapsasın
                var totals = summary.Cells[totalRow - 1];

                for (var c = 1; c < totals.Count; c++)
                {
                    if (totals[c].StartsWith('='))
                    {
                        var formula = RangeEnd().Replace(totals[c], m =>
                            int.Parse(m.Groups["end"].Value) == totalRow - 1 ? m.Groups["head"].Value + totalRow : m.Value);
                        requests.Add(SetCell(summary.SheetId, totalRow + 1, c + 1, formula));
                    }
                }
            }
        }

        // Hepsi tek istekte: biri başarısız olursa hiçbiri uygulanmaz
        await service.Spreadsheets.BatchUpdate(new BatchUpdateSpreadsheetRequest { Requests = requests }, id).ExecuteAsync(ct);
    }

    private static Request SetCell(int sheetId, int row, int col, string value) => new()
    {
        UpdateCells = new UpdateCellsRequest
        {
            Start = new GridCoordinate { SheetId = sheetId, RowIndex = row - 1, ColumnIndex = col - 1 },
            Rows = new List<RowData>
            {
                new()
                {
                    Values = new List<CellData>
                    {
                        new() { UserEnteredValue = value.StartsWith('=') ? new ExtendedValue { FormulaValue = value } : new ExtendedValue { StringValue = value } }
                    }
                }
            },
            Fields = "userEnteredValue"
        }
    };

    // ---------------- Tabloyu okuma ----------------

    private sealed class Tab
    {
        public int SheetId { get; init; }
        public string Title { get; init; } = "";
        public int Index { get; init; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public string? TitleText { get; set; }
        public int TitleRow { get; set; } = 1;
        public int DateCol { get; set; } = 1;
        public int DescCol { get; set; }
        public int IncomeCol { get; set; }
        public int TipCol { get; set; }
        public int ExpenseCol { get; set; }
        public int DataStart { get; set; }
        public int DataEnd { get; set; }
        public (int Row, int Col)? Opening { get; set; }
        public (int Row, int Col)? Carry { get; set; }
    }

    private sealed class Summary
    {
        public int SheetId { get; init; }
        public List<List<string>> Cells { get; init; } = new();
    }

    private sealed class Workbook
    {
        public List<Tab> Tabs { get; } = new();
        public Summary? Summary { get; set; }
        public List<string> AllTitles { get; } = new();
    }

    private static async Task<Workbook> ReadAsync(SheetsService service, string id, CancellationToken ct)
    {
        var get = service.Spreadsheets.Get(id);
        get.Fields = "sheets.properties(sheetId,title,index)";
        var meta = await get.ExecuteAsync(ct);
        var sheets = meta.Sheets.Select(s => s.Properties).ToList();

        var batch = service.Spreadsheets.Values.BatchGet(id);
        batch.Ranges = new Repeatable<string>(sheets.Select(s => $"{Quote(s.Title)}!A1:J{(IsSummary(s.Title) ? 80 : 30)}"));
        batch.ValueRenderOption = SpreadsheetsResource.ValuesResource.BatchGetRequest.ValueRenderOptionEnum.FORMULA;
        var data = await batch.ExecuteAsync(ct);

        var book = new Workbook();

        for (var i = 0; i < sheets.Count; i++)
        {
            var props = sheets[i];
            var cells = (data.ValueRanges[i].Values ?? new List<IList<object>>())
                .Select(row => row.Select(v => Convert.ToString(v, CultureInfo.InvariantCulture) ?? "").ToList())
                .ToList();

            book.AllTitles.Add(props.Title);

            if (IsSummary(props.Title))
            {
                book.Summary = new Summary { SheetId = props.SheetId ?? 0, Cells = cells };
                continue;
            }

            var tab = ParseTab(props, cells);

            if (tab is not null)
            {
                book.Tabs.Add(tab);
            }
        }

        return book;
    }

    private static bool IsSummary(string title) => title.Trim().Equals("Özet", StringComparison.OrdinalIgnoreCase);

    private static Tab? ParseTab(SheetProperties props, List<List<string>> cells)
    {
        string Cell(int row, int col) => row - 1 < cells.Count && col - 1 < cells[row - 1].Count ? cells[row - 1][col - 1].Trim() : "";

        var header = 0;

        for (var r = 1; r <= Math.Min(12, cells.Count) && header == 0; r++)
        {
            if (Cell(r, 1).Equals("Tarih", StringComparison.OrdinalIgnoreCase))
            {
                header = r;
            }
        }

        if (header == 0)
        {
            return null;
        }

        var tab = new Tab { SheetId = props.SheetId ?? 0, Title = props.Title, Index = props.Index ?? 0 };
        var found = false;

        for (var r = 1; r < header && !found; r++)
        {
            if (ParseRange(Cell(r, 1)) is { } range)
            {
                (tab.Start, tab.End) = range;
                tab.TitleText = Cell(r, 1);
                tab.TitleRow = r;
                found = true;
            }
        }

        if (!found)
        {
            return null;
        }

        int Find(string name)
        {
            for (var c = 1; c <= 8; c++)
            {
                if (Cell(header, c).StartsWith(name, StringComparison.OrdinalIgnoreCase)) return c;
            }

            return 0;
        }

        tab.DescCol = Find("Açıklama");
        tab.IncomeCol = Find("Gelir");
        tab.TipCol = Find("Bahşiş");
        tab.ExpenseCol = Find("Gider");

        if (tab.DescCol == 0 || tab.IncomeCol == 0 || tab.ExpenseCol == 0)
        {
            return null;
        }

        tab.DataStart = header + 1;
        tab.DataEnd = header + 50;

        // Sağdaki özet: "Kasa açılışı", "Sonraki haftaya devir", "Toplam gelir" (=SUM(C6:C55) → veri alanı)
        for (var r = 1; r <= cells.Count; r++)
        {
            for (var c = 1; c <= 10; c++)
            {
                var text = Cell(r, c);

                if (text.StartsWith("Kasa açılışı", StringComparison.OrdinalIgnoreCase))
                {
                    tab.Opening = (r, c + 1);
                }
                else if (text.StartsWith("Sonraki", StringComparison.OrdinalIgnoreCase) && text.Contains("devir", StringComparison.OrdinalIgnoreCase))
                {
                    tab.Carry = (r, c + 1);
                }
                else if (text.StartsWith("Toplam gelir", StringComparison.OrdinalIgnoreCase)
                         && SumRange().Match(Cell(r, c + 1)) is { Success: true } sum)
                {
                    tab.DataStart = int.Parse(sum.Groups["start"].Value);
                    tab.DataEnd = int.Parse(sum.Groups["end"].Value);
                }
            }
        }

        return tab.DataEnd >= tab.DataStart ? tab : null;
    }

    private static (DateTime Start, DateTime End)? ParseRange(string text)
    {
        var match = TitleRange().Match(text.Contains('|') ? text[(text.LastIndexOf('|') + 1)..] : text);

        if (!match.Success)
        {
            return null;
        }

        int MonthOf(string name)
        {
            var lower = name.Trim().ToLower(Turkish);
            return Array.FindIndex(Months, m => m == lower || (lower.Length >= 3 && m.StartsWith(lower))) + 1;
        }

        var endMonth = MonthOf(match.Groups["m2"].Value);
        var startMonth = match.Groups["m1"].Value.Length > 0 ? MonthOf(match.Groups["m1"].Value) : endMonth;

        if (endMonth == 0 || startMonth == 0)
        {
            return null;
        }

        var endYear = int.Parse(match.Groups["y2"].Value);
        var startYear = match.Groups["y1"].Value.Length > 0 ? int.Parse(match.Groups["y1"].Value) : startMonth > endMonth ? endYear - 1 : endYear;

        try
        {
            return (new DateTime(startYear, startMonth, int.Parse(match.Groups["d1"].Value)), new DateTime(endYear, endMonth, int.Parse(match.Groups["d2"].Value)));
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    // ---------------- Adlar ----------------

    /// <summary>Tablodaki sayfa adı: "14-20 Ara", "30 Kas-6 Ara".</summary>
    private static string SheetName(DateTime start, DateTime end)
    {
        string Short(DateTime d) => d.ToString("MMM", Turkish).TrimEnd('.');
        return start.Month == end.Month && start.Year == end.Year
            ? $"{start.Day}-{end.Day} {Short(end)}"
            : $"{start.Day} {Short(start)}-{end.Day} {Short(end)}";
    }

    /// <summary>Başlık ve Özet'teki yazım: "14 - 20 Aralık 2026", "30 Kasım - 6 Aralık 2026".</summary>
    private static string Label(DateTime start, DateTime end)
    {
        if (start.Year != end.Year)
        {
            return $"{start.ToString("d MMMM yyyy", Turkish)} - {end.ToString("d MMMM yyyy", Turkish)}";
        }

        return start.Month == end.Month
            ? $"{start.Day} - {end.ToString("d MMMM yyyy", Turkish)}"
            : $"{start.ToString("d MMMM", Turkish)} - {end.ToString("d MMMM yyyy", Turkish)}";
    }

    private static string Quote(string title) => "'" + title.Replace("'", "''") + "'";

    private static string Column(int column)
    {
        var name = "";

        while (column > 0)
        {
            var rest = (column - 1) % 26;
            name = (char)('A' + rest) + name;
            column = (column - 1) / 26;
        }

        return name;
    }

    // ---------------- Bağlantı ve hata mesajları ----------------

    private SheetsService CreateService()
    {
#pragma warning disable CS0618 // FromJson/FromFile yeni sürümlerde "eski" işaretli; hizmet hesabı anahtarı için hâlâ çalışır
        var credential = !string.IsNullOrWhiteSpace(_options.ServiceAccountJson)
            ? GoogleCredential.FromJson(_options.ServiceAccountJson)
            : GoogleCredential.FromFile(_options.ServiceAccountKeyPath!);
#pragma warning restore CS0618

        return new SheetsService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential.CreateScoped(SheetsService.Scope.Spreadsheets),
            ApplicationName = "KirmiziFil"
        });
    }

    /// <summary>Panelde gösterilecek anlaşılır hata.</summary>
    public static string Friendly(Exception ex) => ex switch
    {
        FileNotFoundException or DirectoryNotFoundException => "Hizmet hesabı anahtar dosyası bulunamadı (GoogleSheets:ServiceAccountKeyPath).",
        GoogleApiException { HttpStatusCode: HttpStatusCode.Forbidden } =>
            "Tabloya yazma izni yok: tabloyu hizmet hesabının e-postasıyla “Düzenleyen” olarak paylaş.",
        GoogleApiException { HttpStatusCode: HttpStatusCode.NotFound } => "Tablo bulunamadı: GoogleSheets:SpreadsheetId'yi kontrol et.",
        GoogleApiException g when (g.Message ?? "").Contains("not supported for this document", StringComparison.OrdinalIgnoreCase) =>
            "Dosya .xlsx biçiminde: Drive'da Dosya → Google E-Tablolar olarak kaydet, yeni tablonun adresini kullan.",
        GoogleApiException { HttpStatusCode: (HttpStatusCode)429 } => "Google kısa süreliğine yavaşlattı; birazdan yeniden denenecek.",
        InvalidOperationException => ex.Message,
        _ => "Google tabloya yazılamadı: " + ex.Message
    };

    [GeneratedRegex(@"(?<d1>\d{1,2})\s*(?<m1>\p{L}+)?\s*(?<y1>\d{4})?\s*[-–]\s*(?<d2>\d{1,2})\s*(?<m2>\p{L}+)\s*(?<y2>\d{4})")]
    private static partial Regex TitleRange();

    [GeneratedRegex(@"SUM\(\$?[A-Z]+\$?(?<start>\d+):\$?[A-Z]+\$?(?<end>\d+)\)", RegexOptions.IgnoreCase)]
    private static partial Regex SumRange();

    [GeneratedRegex(@"'(?:[^']|'')+'!")]
    private static partial Regex SheetRef();

    [GeneratedRegex(@"(?<head>\$?[A-Z]+\$?\d+:\$?[A-Z]+\$?)(?<end>\d+)")]
    private static partial Regex RangeEnd();
}
