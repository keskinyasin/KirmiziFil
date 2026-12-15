using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Cash;

/// <summary>Kasa: haftalık dönemler, gelir-gider-bahşiş kayıtları, devir ve pay hesabı.</summary>
public interface ICashService
{
    /// <summary>Dönem ekranı. periodId boşsa bugünün dönemi (yoksa açılır).</summary>
    Task<CashPeriodPageDto?> GetPeriodPageAsync(int? periodId, CashActorDto actor);

    Task<CashEntryDto?> GetEntryAsync(int id);

    /// <summary>Kaydı ekler ya da değiştirir. Başarıda Id: kaydın düştüğü dönem.</summary>
    Task<OperationResultDto> SaveEntryAsync(int? id, CashEntryEditDto dto, CashActorDto actor);

    /// <summary>Başarıda Id: kaydın dönemi.</summary>
    Task<OperationResultDto> DeleteEntryAsync(int id, CashActorDto actor);

    /// <summary>Haftalık toplu giriş: hepsi geçerliyse hepsini kaydeder, biri bile hatalıysa hiçbirini.</summary>
    Task<OperationResultDto> SaveBatchAsync(int periodId, IReadOnlyList<CashEntryEditDto> entries, CashActorDto actor);

    Task<OperationResultDto> ClosePeriodAsync(int id, CashActorDto actor);

    Task<OperationResultDto> ReopenPeriodAsync(int id, CashActorDto actor);

    Task<OperationResultDto> UpdatePeriodAsync(int id, decimal carryOver, decimal? openingOverride, string? note, CashActorDto actor);

    /// <summary>Tarih aralığıyla kesişen dönemlerin hesabı, eskiden yeniye.</summary>
    Task<List<CashPeriodSummaryDto>> GetSummariesAsync(DateTime from, DateTime to, CashActorDto actor);

    Task<List<CashEntryDto>> GetEntriesAsync(DateTime from, DateTime to);

    /// <summary>İlk dönemin başı ile son dönemin sonu (kasa boşsa null).</summary>
    Task<(DateTime From, DateTime To)?> GetRangeAsync();

    Task<CashStatsDto> GetStatsAsync(DateTime from, DateTime to, CashActorDto actor);

    Task<CashSettingsDto> GetSettingsAsync();

    Task<OperationResultDto> SaveSettingsAsync(decimal defaultCarryOver, IReadOnlyList<CashShareholderDto> shareholders, CashActorDto actor);

    Task<OperationResultDto> SaveCategoryAsync(int? id, string name, CashEntryType type, bool archived, CashActorDto actor);
}

public class CashService : ICashService
{
    /// <summary>İlk açılışta eklenen kategoriler.</summary>
    public static readonly IReadOnlyList<(string Name, CashEntryType Type)> DefaultCategories =
    [
        ("Kafe satışı", CashEntryType.Income),
        ("Etkinlik", CashEntryType.Income),
        ("Bağış / dayanışma", CashEntryType.Income),
        ("İkinci el", CashEntryType.Income),
        ("Mekân kullanımı / kira", CashEntryType.Income),
        ("Diğer gelir", CashEntryType.Income),
        ("Market / mutfak", CashEntryType.Expense),
        ("Malzeme / hırdavat", CashEntryType.Expense),
        ("Basılı iş / tanıtım", CashEntryType.Expense),
        ("Ulaşım", CashEntryType.Expense),
        ("Ücret / emek", CashEntryType.Expense),
        ("Diğer gider", CashEntryType.Expense)
    ];

    private readonly ICashRepository _cash;

    public CashService(ICashRepository cash)
    {
        _cash = cash;
    }

    // ================= Dönem ekranı =================

    public async Task<CashPeriodPageDto?> GetPeriodPageAsync(int? periodId, CashActorDto actor)
    {
        await EnsureDefaultsAsync();

        var period = periodId is int id ? await _cash.GetPeriodAsync(id) : await GetOrCreatePeriodAsync(DateTime.Today);

        if (period is null)
        {
            return null;
        }

        var all = await _cash.GetPeriodsAsync();
        var index = all.FindIndex(p => p.Id == period.Id);
        var entries = await _cash.GetEntriesAsync(period.StartDate, period.EndDate);
        var names = await _cash.GetUserNamesAsync(entries.SelectMany(e => new[] { e.CreatedByUserId, e.UpdatedByUserId ?? 0 })
            .Append(period.ClosedByUserId ?? 0).Where(x => x > 0));
        var shareholders = await _cash.GetShareholdersAsync();

        var page = new CashPeriodPageDto
        {
            Period = Summarize(period, OpeningOf(all, index), entries, shareholders, actor, names),
            Entries = entries.OrderByDescending(e => e.Date).ThenByDescending(e => e.Id).Select(e => ToDto(e, names)).ToList(),
            PreviousId = index > 0 ? all[index - 1].Id : null,
            NextId = index >= 0 && index < all.Count - 1 ? all[index + 1].Id : null,
            CanEdit = CanEdit(period, actor),
            Categories = (await _cash.GetCategoriesAsync()).Select(ToDto).ToList(),
            RecentDescriptions = actor.CanWrite ? await _cash.GetRecentDescriptionsAsync(40) : new List<string>()
        };

        if (actor.IsAdmin)
        {
            var logs = await _cash.GetLogsAsync(period.Id, 50);
            var logNames = await _cash.GetUserNamesAsync(logs.Select(l => l.UserId));
            page.Logs = logs.Select(l => new CashLogDto
            {
                At = l.CreatedAt,
                UserName = logNames.GetValueOrDefault(l.UserId, "?"),
                Action = l.Action,
                Summary = l.Summary
            }).ToList();
        }

        return page;
    }

    public async Task<CashEntryDto?> GetEntryAsync(int id)
    {
        var entry = await _cash.GetEntryAsync(id);

        if (entry is null)
        {
            return null;
        }

        var names = await _cash.GetUserNamesAsync(new[] { entry.CreatedByUserId, entry.UpdatedByUserId ?? 0 }.Where(x => x > 0));
        return ToDto(entry, names);
    }

    // ================= Kayıtlar =================

    public async Task<OperationResultDto> SaveEntryAsync(int? id, CashEntryEditDto dto, CashActorDto actor)
    {
        if (!actor.CanWrite)
        {
            return OperationResultDto.Fail("Kasaya yazma iznin yok.");
        }

        var description = (dto.Description ?? "").Trim();
        var date = dto.Date.Date;

        if (!Enum.IsDefined(dto.Type))
        {
            return OperationResultDto.Fail("Gelir, gider ya da bahşiş seç.");
        }

        if (dto.Amount <= 0)
        {
            return OperationResultDto.Fail("Tutar sıfırdan büyük olmalı.");
        }

        if (date < new DateTime(2020, 1, 1) || date > DateTime.Today.AddDays(1))
        {
            return OperationResultDto.Fail("Tarih geçerli değil (ileri bir tarih yazılamaz).");
        }

        if (description.Length == 0)
        {
            description = CashFormat.TypeName(dto.Type);
        }

        int? categoryId = null;

        if (dto.CategoryId is int cid && dto.Type != CashEntryType.Tip)
        {
            var category = (await _cash.GetCategoriesAsync()).FirstOrDefault(c => c.Id == cid);

            if (category is null || category.Type != dto.Type)
            {
                return OperationResultDto.Fail("Seçilen kategori bu türe uymuyor.");
            }

            categoryId = cid;
        }

        var target = await GetOrCreatePeriodAsync(date);

        if (!CanEdit(target, actor))
        {
            return OperationResultDto.Fail($"{target.StartDate:dd.MM}–{target.EndDate:dd.MM.yyyy} dönemi kapatıldı; değişiklik için yöneticiye yaz.");
        }

        CashEntry entry;
        string action;
        string before = "";

        if (id is int entryId)
        {
            var found = await _cash.GetEntryAsync(entryId);

            if (found is null)
            {
                return OperationResultDto.Fail("Kayıt bulunamadı; silinmiş olabilir.");
            }

            entry = found;

            var current = await _cash.GetPeriodForDateAsync(entry.Date);

            if (current is not null && !CanEdit(current, actor))
            {
                return OperationResultDto.Fail("Bu kaydın dönemi kapatıldı; değişiklik için yöneticiye yaz.");
            }

            before = Describe(entry.Type, entry.Amount, entry.Description, entry.Date);
            entry.UpdatedByUserId = actor.UserId;
            entry.UpdatedAt = DateTime.Now;
            action = "değiştirdi";
        }
        else
        {
            entry = new CashEntry { CreatedByUserId = actor.UserId };
            _cash.Add(entry);
            action = "ekledi";
        }

        entry.Date = date;
        entry.Type = dto.Type;
        entry.Amount = Math.Round(dto.Amount, 2);
        entry.Description = description.Length > 200 ? description[..200] : description;
        entry.CategoryId = categoryId;
        entry.Note = Clean(dto.Note, 500);

        await _cash.SaveAsync();

        var after = Describe(entry.Type, entry.Amount, entry.Description, entry.Date);
        Log(entry.Id, target.Id, actor, action, before.Length > 0 && before != after ? $"{before} → {after}" : after);
        await _cash.SaveAsync();

        var message = id is null
            ? $"{CashFormat.TypeName(entry.Type)} eklendi: {CashFormat.Money(entry.Amount)} · {entry.Description}"
            : "Kayıt güncellendi.";

        return new OperationResultDto { Succeeded = true, Id = target.Id, Message = message };
    }

    public async Task<OperationResultDto> DeleteEntryAsync(int id, CashActorDto actor)
    {
        if (!actor.CanWrite)
        {
            return OperationResultDto.Fail("Kasaya yazma iznin yok.");
        }

        var entry = await _cash.GetEntryAsync(id);

        if (entry is null)
        {
            return OperationResultDto.Fail("Kayıt bulunamadı.");
        }

        var period = await _cash.GetPeriodForDateAsync(entry.Date);

        if (period is not null && !CanEdit(period, actor))
        {
            return OperationResultDto.Fail("Bu kaydın dönemi kapatıldı; silmek için yöneticiye yaz.");
        }

        var summary = Describe(entry.Type, entry.Amount, entry.Description, entry.Date);
        _cash.Remove(entry);
        Log(null, period?.Id, actor, "sildi", summary);
        await _cash.SaveAsync();

        return new OperationResultDto { Succeeded = true, Id = period?.Id, Message = $"Silindi: {summary}" };
    }

    public async Task<OperationResultDto> SaveBatchAsync(int periodId, IReadOnlyList<CashEntryEditDto> entries, CashActorDto actor)
    {
        if (!actor.CanWrite)
        {
            return OperationResultDto.Fail("Kasaya yazma iznin yok.");
        }

        var period = await _cash.GetPeriodAsync(periodId);

        if (period is null)
        {
            return OperationResultDto.Fail("Dönem bulunamadı.");
        }

        if (!CanEdit(period, actor))
        {
            return OperationResultDto.Fail("Bu dönem kapatıldı; değişiklik için yöneticiye yaz.");
        }

        if (entries.Count == 0)
        {
            return OperationResultDto.Fail("Kaydedilecek satır yok: en az bir satıra tutar yaz.");
        }

        var categories = await _cash.GetCategoriesAsync();
        var errors = new List<string>();

        for (var i = 0; i < entries.Count; i++)
        {
            var e = entries[i];

            if (e.Date.Date < period.StartDate || e.Date.Date > period.EndDate)
            {
                errors.Add($"{i + 1}. kayıt: tarih {period.StartDate:dd.MM}–{period.EndDate:dd.MM.yyyy} arasında olmalı.");
            }
            else if (e.Date.Date > DateTime.Today.AddDays(1))
            {
                errors.Add($"{i + 1}. kayıt: ileri bir tarih yazılamaz.");
            }

            if (e.Amount <= 0)
            {
                errors.Add($"{i + 1}. kayıt: tutar sıfırdan büyük olmalı.");
            }
        }

        if (errors.Count > 0)
        {
            return OperationResultDto.Fail(errors);
        }

        foreach (var e in entries)
        {
            var description = (e.Description ?? "").Trim();
            description = description.Length == 0 ? CashFormat.TypeName(e.Type) : description.Length > 200 ? description[..200] : description;
            var category = e.CategoryId is int cid && e.Type != CashEntryType.Tip
                ? categories.FirstOrDefault(c => c.Id == cid && c.Type == e.Type)
                : null;

            _cash.Add(new CashEntry
            {
                Date = e.Date.Date,
                Type = e.Type,
                Amount = Math.Round(e.Amount, 2),
                Description = description,
                CategoryId = category?.Id,
                Note = Clean(e.Note, 500),
                CreatedByUserId = actor.UserId
            });
        }

        var income = entries.Where(e => e.Type == CashEntryType.Income).Sum(e => e.Amount);
        var expense = entries.Where(e => e.Type == CashEntryType.Expense).Sum(e => e.Amount);
        var tips = entries.Where(e => e.Type == CashEntryType.Tip).Sum(e => e.Amount);
        var summary = $"Toplu giriş: {entries.Count} kayıt · gelir {CashFormat.Money(income)} · gider {CashFormat.Money(expense)} · bahşiş {CashFormat.Money(tips)}";
        Log(null, period.Id, actor, "ekledi", summary);
        await _cash.SaveAsync();

        return new OperationResultDto { Succeeded = true, Id = period.Id, Message = summary.Replace("Toplu giriş: ", "Kaydedildi: ") };
    }

    // ================= Dönemler =================

    public async Task<OperationResultDto> ClosePeriodAsync(int id, CashActorDto actor)
    {
        if (!actor.IsAdmin)
        {
            return OperationResultDto.Fail("Dönemi yalnızca yönetici kapatabilir.");
        }

        var period = await _cash.GetPeriodAsync(id);

        if (period is null)
        {
            return OperationResultDto.Fail("Dönem bulunamadı.");
        }

        if (period.IsClosed)
        {
            return OperationResultDto.Ok("Dönem zaten kapalı.");
        }

        // O anki oranlar döneme yazılır; ayarlar sonradan değişse de bu dönemin payları değişmez
        _cash.RemoveShares(period.Shares.ToList());
        period.Shares = (await _cash.GetShareholdersAsync()).Select(s => new CashPeriodShare
        {
            Name = s.Name,
            IncomeShare = s.IncomeShare,
            TipShare = s.TipShare,
            SortOrder = s.SortOrder
        }).ToList();

        period.IsClosed = true;
        period.ClosedAt = DateTime.Now;
        period.ClosedByUserId = actor.UserId;
        Log(null, period.Id, actor, "kapattı", $"{CashFormat.Range(period.StartDate, period.EndDate)} dönemi kapatıldı");
        await _cash.SaveAsync();

        return OperationResultDto.Ok("Dönem kapatıldı. Artık yalnızca yönetici değiştirebilir.");
    }

    public async Task<OperationResultDto> ReopenPeriodAsync(int id, CashActorDto actor)
    {
        if (!actor.IsAdmin)
        {
            return OperationResultDto.Fail("Dönemi yalnızca yönetici yeniden açabilir.");
        }

        var period = await _cash.GetPeriodAsync(id);

        if (period is null)
        {
            return OperationResultDto.Fail("Dönem bulunamadı.");
        }

        period.IsClosed = false;
        period.ClosedAt = null;
        period.ClosedByUserId = null;
        _cash.RemoveShares(period.Shares.ToList());
        period.Shares.Clear();
        Log(null, period.Id, actor, "açtı", $"{CashFormat.Range(period.StartDate, period.EndDate)} dönemi yeniden açıldı");
        await _cash.SaveAsync();

        return OperationResultDto.Ok("Dönem yeniden açıldı; paylar güncel ayarlarla hesaplanıyor.");
    }

    public async Task<OperationResultDto> UpdatePeriodAsync(int id, decimal carryOver, decimal? openingOverride, string? note, CashActorDto actor)
    {
        if (!actor.IsAdmin)
        {
            return OperationResultDto.Fail("Devri yalnızca yönetici değiştirebilir.");
        }

        var period = await _cash.GetPeriodAsync(id);

        if (period is null)
        {
            return OperationResultDto.Fail("Dönem bulunamadı.");
        }

        if (carryOver < 0 || openingOverride < 0)
        {
            return OperationResultDto.Fail("Tutar eksi olamaz.");
        }

        var before = $"devir {CashFormat.Money(period.CarryOver)}";
        period.CarryOver = Math.Round(carryOver, 2);
        period.OpeningOverride = openingOverride is decimal o ? Math.Round(o, 2) : null;
        period.Note = Clean(note, 500);
        Log(null, period.Id, actor, "değiştirdi", $"{before} → devir {CashFormat.Money(period.CarryOver)}"
            + (period.OpeningOverride is decimal open ? $", açılış elle {CashFormat.Money(open)}" : ""));
        await _cash.SaveAsync();

        return OperationResultDto.Ok("Dönem ayarları kaydedildi.");
    }

    public async Task<List<CashPeriodSummaryDto>> GetSummariesAsync(DateTime from, DateTime to, CashActorDto actor)
    {
        var all = await _cash.GetPeriodsAsync();
        var shareholders = await _cash.GetShareholdersAsync();
        var selected = all.Select((p, i) => (p, i)).Where(x => x.p.EndDate >= from.Date && x.p.StartDate <= to.Date).ToList();

        if (selected.Count == 0)
        {
            return new List<CashPeriodSummaryDto>();
        }

        var entries = await _cash.GetEntriesAsync(selected[0].p.StartDate, selected[^1].p.EndDate);
        var names = await _cash.GetUserNamesAsync(selected.Select(x => x.p.ClosedByUserId ?? 0).Where(x => x > 0));

        return selected.Select(x => Summarize(x.p, OpeningOf(all, x.i),
            entries.Where(e => e.Date >= x.p.StartDate && e.Date <= x.p.EndDate).ToList(), shareholders, actor, names)).ToList();
    }

    public async Task<List<CashEntryDto>> GetEntriesAsync(DateTime from, DateTime to)
    {
        var entries = await _cash.GetEntriesAsync(from, to);
        var names = await _cash.GetUserNamesAsync(entries.SelectMany(e => new[] { e.CreatedByUserId, e.UpdatedByUserId ?? 0 }).Where(x => x > 0));
        return entries.Select(e => ToDto(e, names)).ToList();
    }

    public async Task<(DateTime From, DateTime To)?> GetRangeAsync()
    {
        var all = await _cash.GetPeriodsAsync();
        return all.Count == 0 ? null : (all[0].StartDate, all[^1].EndDate);
    }

    // ================= İstatistik =================

    public async Task<CashStatsDto> GetStatsAsync(DateTime from, DateTime to, CashActorDto actor)
    {
        var entries = await _cash.GetEntriesAsync(from, to);
        var periods = await GetSummariesAsync(from, to, actor);

        static List<CashAmountRow> ByCategory(IEnumerable<CashEntry> rows, string empty) => rows
            .GroupBy(e => e.Category?.Name ?? empty)
            .Select(g => new CashAmountRow(g.Key, g.Sum(e => e.Amount), g.Count()))
            .OrderByDescending(r => r.Amount)
            .ToList();

        var stats = new CashStatsDto
        {
            From = from.Date,
            To = to.Date,
            Income = entries.Where(e => e.Type == CashEntryType.Income).Sum(e => e.Amount),
            Expense = entries.Where(e => e.Type == CashEntryType.Expense).Sum(e => e.Amount),
            Tips = entries.Where(e => e.Type == CashEntryType.Tip).Sum(e => e.Amount),
            EntryCount = entries.Count,
            Periods = periods,
            IncomeByCategory = ByCategory(entries.Where(e => e.Type == CashEntryType.Income), "Kategorisiz"),
            ExpenseByCategory = ByCategory(entries.Where(e => e.Type == CashEntryType.Expense), "Kategorisiz"),
            TopIncomeItems = entries.Where(e => e.Type == CashEntryType.Income)
                .GroupBy(e => NormalizeItem(e.Description))
                .Select(g => new CashAmountRow(g.First().Description.Trim(), g.Sum(e => e.Amount), g.Count()))
                .OrderByDescending(r => r.Amount).Take(12).ToList(),
            Months = entries
                .GroupBy(e => new DateTime(e.Date.Year, e.Date.Month, 1))
                .OrderBy(g => g.Key)
                .Select(g => new CashMonthRow(g.Key,
                    g.Where(e => e.Type == CashEntryType.Income).Sum(e => e.Amount),
                    g.Where(e => e.Type == CashEntryType.Expense).Sum(e => e.Amount),
                    g.Where(e => e.Type == CashEntryType.Tip).Sum(e => e.Amount)))
                .ToList()
        };

        if (actor.CanSeeShares)
        {
            stats.ShareTotals = periods.SelectMany(p => p.Shares)
                .GroupBy(s => s.Name)
                .Select(g => new CashAmountRow(g.Key, g.Sum(s => s.Total), g.Count()))
                .OrderByDescending(r => r.Amount)
                .ToList();
        }

        return stats;
    }

    // ================= Ayarlar =================

    public async Task<CashSettingsDto> GetSettingsAsync()
    {
        await EnsureDefaultsAsync();
        var settings = await _cash.GetSettingsAsync();

        return new CashSettingsDto
        {
            DefaultCarryOver = settings.DefaultCarryOver,
            Shareholders = (await _cash.GetShareholdersAsync())
                .Select(s => new CashShareholderDto { Name = s.Name, IncomeShare = s.IncomeShare, TipShare = s.TipShare })
                .ToList(),
            Categories = (await _cash.GetCategoriesAsync()).Select(ToDto).ToList()
        };
    }

    public async Task<OperationResultDto> SaveSettingsAsync(decimal defaultCarryOver, IReadOnlyList<CashShareholderDto> shareholders, CashActorDto actor)
    {
        if (!actor.IsAdmin)
        {
            return OperationResultDto.Fail("Kasa ayarlarını yalnızca yönetici değiştirebilir.");
        }

        var rows = shareholders.Where(s => !string.IsNullOrWhiteSpace(s.Name)).ToList();
        var errors = new List<string>();

        if (defaultCarryOver < 0)
        {
            errors.Add("Devir tutarı eksi olamaz.");
        }

        if (rows.Any(s => s.IncomeShare < 0 || s.IncomeShare > 1 || s.TipShare < 0 || s.TipShare > 1))
        {
            errors.Add("Oranlar %0 ile %100 arasında olmalı.");
        }

        if (rows.Count > 0 && Math.Abs(rows.Sum(s => s.IncomeShare) - 1) > 0.0001m)
        {
            errors.Add($"Gelir payları toplamı %100 olmalı (şu an {CashFormat.Percent(rows.Sum(s => s.IncomeShare))}).");
        }

        if (rows.Count > 0 && Math.Abs(rows.Sum(s => s.TipShare) - 1) > 0.0001m)
        {
            errors.Add($"Bahşiş payları toplamı %100 olmalı (şu an {CashFormat.Percent(rows.Sum(s => s.TipShare))}).");
        }

        if (errors.Count > 0)
        {
            return OperationResultDto.Fail(errors);
        }

        var settings = await _cash.GetSettingsAsync();
        settings.DefaultCarryOver = Math.Round(defaultCarryOver, 2);

        foreach (var old in await _cash.GetShareholdersAsync())
        {
            _cash.Remove(old);
        }

        for (var i = 0; i < rows.Count; i++)
        {
            var name = rows[i].Name.Trim();
            _cash.Add(new CashShareholder
            {
                Name = name.Length > 60 ? name[..60] : name,
                IncomeShare = Math.Round(rows[i].IncomeShare, 4),
                TipShare = Math.Round(rows[i].TipShare, 4),
                SortOrder = i + 1
            });
        }

        Log(null, null, actor, "değiştirdi", "Kasa ayarları: devir " + CashFormat.Money(settings.DefaultCarryOver) + "; "
            + string.Join(", ", rows.Select(r => $"{r.Name.Trim()} {CashFormat.Percent(r.IncomeShare)}/{CashFormat.Percent(r.TipShare)}")));
        await _cash.SaveAsync();

        return OperationResultDto.Ok("Ayarlar kaydedildi. Açık dönemlerin payları yeni oranlarla hesaplanır; kapalı dönemler değişmez.");
    }

    public async Task<OperationResultDto> SaveCategoryAsync(int? id, string name, CashEntryType type, bool archived, CashActorDto actor)
    {
        if (!actor.IsAdmin)
        {
            return OperationResultDto.Fail("Kategorileri yalnızca yönetici değiştirebilir.");
        }

        name = (name ?? "").Trim();

        if (name.Length == 0 || name.Length > 60)
        {
            return OperationResultDto.Fail("Kategori adı 1–60 karakter olmalı.");
        }

        if (type is not (CashEntryType.Income or CashEntryType.Expense))
        {
            return OperationResultDto.Fail("Kategori gelir ya da gider için olmalı.");
        }

        var categories = await _cash.GetCategoriesAsync();

        if (categories.Any(c => c.Id != id && c.Type == type && string.Equals(c.Name, name, StringComparison.CurrentCultureIgnoreCase)))
        {
            return OperationResultDto.Fail("Bu adda bir kategori zaten var.");
        }

        var category = id is int cid ? categories.FirstOrDefault(c => c.Id == cid) : null;

        if (id is not null && category is null)
        {
            return OperationResultDto.Fail("Kategori bulunamadı.");
        }

        if (category is null)
        {
            category = new CashCategory { Type = type, SortOrder = categories.Where(c => c.Type == type).Select(c => c.SortOrder).DefaultIfEmpty(0).Max() + 1 };
            _cash.Add(category);
        }

        category.Name = name;
        category.IsArchived = archived;
        await _cash.SaveAsync();

        return OperationResultDto.Ok($"“{name}” kaydedildi.");
    }

    // ================= Yardımcılar =================

    /// <summary>Tarihi kapsayan dönem; yoksa o haftanın (Pazartesi–Pazar) dönemi açılır, komşu dönemlerle çakışmaz.</summary>
    internal async Task<CashPeriod> GetOrCreatePeriodAsync(DateTime date)
    {
        var day = date.Date;
        var existing = await _cash.GetPeriodForDateAsync(day);

        if (existing is not null)
        {
            return existing;
        }

        var start = WeekStart(day);
        var end = start.AddDays(6);
        var previous = await _cash.GetPreviousPeriodAsync(day);
        var next = await _cash.GetNextPeriodAsync(day);

        if (previous is not null && previous.EndDate >= start)
        {
            start = previous.EndDate.AddDays(1);
        }

        if (next is not null && next.StartDate <= end)
        {
            end = next.StartDate.AddDays(-1);
        }

        var settings = await _cash.GetSettingsAsync();
        var period = new CashPeriod { StartDate = start, EndDate = end, CarryOver = settings.DefaultCarryOver };
        _cash.Add(period);
        await _cash.SaveAsync();

        return period;
    }

    public static DateTime WeekStart(DateTime day)
    {
        var offset = ((int)day.DayOfWeek + 6) % 7; // Pazartesi = 0
        return day.Date.AddDays(-offset);
    }

    private async Task EnsureDefaultsAsync()
    {
        var changed = false;

        if ((await _cash.GetCategoriesAsync()).Count == 0)
        {
            var order = 0;

            foreach (var (name, type) in DefaultCategories)
            {
                _cash.Add(new CashCategory { Name = name, Type = type, SortOrder = ++order });
            }

            changed = true;
        }

        await _cash.GetSettingsAsync(); // yoksa varsayılan satır eklenir
        changed = true;

        if (changed)
        {
            await _cash.SaveAsync();
        }
    }

    private static bool CanEdit(CashPeriod period, CashActorDto actor) => actor.CanWrite && (!period.IsClosed || actor.IsAdmin);

    /// <summary>Açılış: elle yazılmışsa o, değilse önceki dönemin devri (ilk dönemde 0).</summary>
    private static decimal OpeningOf(List<CashPeriod> ordered, int index)
    {
        if (index < 0)
        {
            return 0;
        }

        var period = ordered[index];
        return period.OpeningOverride ?? (index > 0 ? ordered[index - 1].CarryOver : 0);
    }

    internal static CashPeriodSummaryDto Summarize(CashPeriod period, decimal opening, IReadOnlyCollection<CashEntry> entries,
        IReadOnlyList<CashShareholder> shareholders, CashActorDto actor, IReadOnlyDictionary<int, string> names)
    {
        var summary = new CashPeriodSummaryDto
        {
            Id = period.Id,
            StartDate = period.StartDate,
            EndDate = period.EndDate,
            IsClosed = period.IsClosed,
            ClosedAt = period.ClosedAt,
            ClosedBy = period.ClosedByUserId is int u ? names.GetValueOrDefault(u) : null,
            Note = period.Note,
            Opening = opening,
            Income = entries.Where(e => e.Type == CashEntryType.Income).Sum(e => e.Amount),
            Expense = entries.Where(e => e.Type == CashEntryType.Expense).Sum(e => e.Amount),
            Tips = entries.Where(e => e.Type == CashEntryType.Tip).Sum(e => e.Amount),
            CarryOver = period.CarryOver,
            EntryCount = entries.Count
        };

        if (actor.CanSeeShares)
        {
            // Kapalı dönemde o günkü oranlar, açık dönemde güncel ayarlar
            var rates = period.IsClosed && period.Shares.Count > 0
                ? period.Shares.OrderBy(s => s.SortOrder).Select(s => (s.Name, s.IncomeShare, s.TipShare))
                : shareholders.Select(s => (s.Name, s.IncomeShare, s.TipShare));

            summary.Shares = rates.Select(r => new CashShareDto
            {
                Name = r.Name,
                IncomeShare = r.IncomeShare,
                TipShare = r.TipShare,
                FromIncome = Math.Round(summary.Distributable * r.IncomeShare, 2),
                FromTips = Math.Round(summary.Tips * r.TipShare, 2)
            }).ToList();
        }

        return summary;
    }

    private static CashEntryDto ToDto(CashEntry e, IReadOnlyDictionary<int, string> names) => new()
    {
        Id = e.Id,
        Date = e.Date,
        Type = e.Type,
        Amount = e.Amount,
        Description = e.Description,
        CategoryId = e.CategoryId,
        CategoryName = e.Category?.Name,
        Note = e.Note,
        CreatedBy = names.GetValueOrDefault(e.CreatedByUserId, "?"),
        CreatedAt = e.CreatedAt,
        UpdatedBy = e.UpdatedByUserId is int u ? names.GetValueOrDefault(u, "?") : null,
        UpdatedAt = e.UpdatedAt
    };

    private static CashCategoryDto ToDto(CashCategory c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        Type = c.Type,
        IsArchived = c.IsArchived
    };

    private void Log(int? entryId, int? periodId, CashActorDto actor, string action, string summary)
    {
        _cash.Add(new CashLog
        {
            EntryId = entryId,
            PeriodId = periodId,
            UserId = actor.UserId,
            Action = action,
            Summary = summary.Length > 400 ? summary[..400] : summary
        });
    }

    internal static string Describe(CashEntryType type, decimal amount, string description, DateTime date) =>
        $"{CashFormat.TypeName(type)} {CashFormat.Money(amount)} · {description} ({date:dd.MM.yyyy})";

    /// <summary>"Çay", "çay ", "ÇAY" aynı kalem sayılsın.</summary>
    private static string NormalizeItem(string text) =>
        string.Join(' ', (text ?? "").Trim().ToLower(new System.Globalization.CultureInfo("tr-TR")).Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static string? Clean(string? value, int max)
    {
        var text = (value ?? "").Trim();
        return text.Length == 0 ? null : text.Length > max ? text[..max] : text;
    }
}
