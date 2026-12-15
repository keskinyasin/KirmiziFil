using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Cash;

/// <summary>Kasa ↔ Excel: dönemleri .xlsx olarak indirme ve eski Excel tablosunu içe aktarma.</summary>
public interface ICashExcelService
{
    /// <summary>Aralıktaki dönemler: bir özet sayfası ve her dönem için bir sayfa.</summary>
    Task<byte[]> ExportAsync(DateTime from, DateTime to, CashActorDto actor);

    /// <summary>Dosyayı okur, hiçbir şey kaydetmeden ne aktarılacağını gösterir.</summary>
    Task<CashImportPreviewDto> PreviewAsync(Stream file, CashImportOptionsDto options);

    Task<OperationResultDto> ImportAsync(Stream file, CashImportOptionsDto options, CashActorDto actor);
}

public partial class CashExcelService : ICashExcelService
{
    private const string MoneyFormat = "#,##0.00 \"₺\"";
    private static readonly CultureInfo Turkish = new("tr-TR");

    private static readonly string[] Months =
        ["ocak", "şubat", "mart", "nisan", "mayıs", "haziran", "temmuz", "ağustos", "eylül", "ekim", "kasım", "aralık"];

    /// <summary>Açıklamadan kategori tahmini: ilk eşleşen kazanır.</summary>
    private static readonly (CashEntryType Type, string Category, string[] Words)[] CategoryHints =
    [
        (CashEntryType.Income, "Bağış / dayanışma", ["bağış", "dayanışma", "iban"]),
        (CashEntryType.Income, "Mekân kullanımı / kira", ["kira", "toplantı", "meclis"]),
        (CashEntryType.Income, "Etkinlik", ["thai", "tiyatro", "film", "gösterim", "oyun", "piknik", "sosyodrama", "konferans", "etkinlik", "konser", "atölye"]),
        (CashEntryType.Income, "İkinci el", ["kıyafet", "mont", "fular", "ikinci el"]),
        (CashEntryType.Income, "Kafe satışı", ["çay", "kahve", "çorba", "içecek", "soda", "kupa", "fincan", "mutfak", "limonata", "tost"]),
        (CashEntryType.Expense, "Malzeme / hırdavat", ["hırdavat", "boya", "musluk", "çaydanlık", "malzeme"]),
        (CashEntryType.Expense, "Basılı iş / tanıtım", ["flyer", "afiş", "baskı", "broşür"]),
        (CashEntryType.Expense, "Ulaşım", ["taksi", "benzin", "yol", "kargo"]),
        (CashEntryType.Expense, "Ücret / emek", ["ücret", "maaş", "çalışan"]),
        (CashEntryType.Expense, "Market / mutfak", ["market", "alışveriş", "simit", "yemek", "ıhlamur", "ada çayı", "mutfak"])
    ];

    private readonly ICashRepository _cash;
    private readonly ICashService _service;

    public CashExcelService(ICashRepository cash, ICashService service)
    {
        _cash = cash;
        _service = service;
    }

    // ===================== Dışa aktarma =====================

    public async Task<byte[]> ExportAsync(DateTime from, DateTime to, CashActorDto actor)
    {
        var periods = await _service.GetSummariesAsync(from, to, actor);
        var entries = periods.Count == 0
            ? new List<CashEntryDto>()
            : await _service.GetEntriesAsync(periods[0].StartDate, periods[^1].EndDate);
        var shareNames = periods.SelectMany(p => p.Shares.Select(s => s.Name)).Distinct().ToList();

        using var workbook = new XLWorkbook();

        // ---- Özet
        var summary = workbook.Worksheets.Add("Özet");
        summary.Cell(1, 1).Value = "Kırmızı Fil · Kasa özeti";
        summary.Cell(1, 1).Style.Font.Bold = true;
        summary.Cell(1, 1).Style.Font.FontSize = 14;
        summary.Cell(2, 1).Value = periods.Count == 0 ? "Bu aralıkta dönem yok." : $"{CashFormat.Range(periods[0].StartDate, periods[^1].EndDate)} · indirildi: {DateTime.Now:dd.MM.yyyy HH:mm}";

        var headers = new List<string> { "Dönem", "Açılış", "Gelir", "Gider", "Kasadaki para", "Devir", "Paylaştırılacak", "Bahşiş" };
        headers.AddRange(shareNames.Select(n => n + " toplam"));
        headers.Add("Durum");
        WriteHeader(summary, 4, headers);

        var row = 5;

        foreach (var p in periods)
        {
            var col = 1;
            summary.Cell(row, col++).Value = p.Label;

            foreach (var amount in new[] { p.Opening, p.Income, p.Expense, p.CashInBox, p.CarryOver, p.Distributable, p.Tips })
            {
                Money(summary.Cell(row, col++), amount);
            }

            foreach (var name in shareNames)
            {
                Money(summary.Cell(row, col++), p.Shares.FirstOrDefault(s => s.Name == name)?.Total ?? 0);
            }

            summary.Cell(row, col).Value = p.IsClosed ? "Kapalı" : "Açık";
            row++;
        }

        if (periods.Count > 0)
        {
            summary.Cell(row, 1).Value = "TOPLAM";
            Money(summary.Cell(row, 3), periods.Sum(p => p.Income));
            Money(summary.Cell(row, 4), periods.Sum(p => p.Expense));
            Money(summary.Cell(row, 7), periods.Sum(p => p.Distributable));
            Money(summary.Cell(row, 8), periods.Sum(p => p.Tips));

            for (var i = 0; i < shareNames.Count; i++)
            {
                Money(summary.Cell(row, 9 + i), periods.Sum(p => p.Shares.FirstOrDefault(s => s.Name == shareNames[i])?.Total ?? 0));
            }

            summary.Row(row).Style.Font.Bold = true;
            summary.Range(row, 1, row, headers.Count).Style.Border.TopBorder = XLBorderStyleValues.Thin;
        }

        summary.Column(1).Width = 30;

        for (var c = 2; c <= headers.Count; c++)
        {
            summary.Column(c).Width = 16;
        }

        summary.SheetView.FreezeRows(4);

        // ---- Her dönem bir sayfa
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Özet" };

        foreach (var p in periods)
        {
            var sheet = workbook.Worksheets.Add(SheetName(p.StartDate, p.EndDate, usedNames));
            sheet.Cell(1, 1).Value = $"Kasa · {p.Label}" + (p.IsClosed ? " · kapalı" : "");
            sheet.Cell(1, 1).Style.Font.Bold = true;
            sheet.Cell(1, 1).Style.Font.FontSize = 13;

            WriteHeader(sheet, 3, ["Tarih", "Açıklama", "Kategori", "Gelir", "Bahşiş", "Gider", "Not", "Ekleyen"]);

            var r = 4;

            foreach (var e in entries.Where(x => x.Date >= p.StartDate && x.Date <= p.EndDate).OrderBy(x => x.Date).ThenBy(x => x.Id))
            {
                sheet.Cell(r, 1).Value = e.Date;
                sheet.Cell(r, 1).Style.NumberFormat.Format = "dd.mm.yyyy";
                sheet.Cell(r, 2).Value = e.Description;
                sheet.Cell(r, 3).Value = e.CategoryName ?? "";
                Money(sheet.Cell(r, e.Type switch { CashEntryType.Income => 4, CashEntryType.Tip => 5, _ => 6 }), e.Amount);
                sheet.Cell(r, 7).Value = e.Note ?? "";
                sheet.Cell(r, 8).Value = e.CreatedBy;
                r++;
            }

            // Sağda dönem özeti (Excel'deki düzen)
            var lines = new List<(string Label, decimal Amount)>
            {
                ("Kasa açılışı (önceki dönemden devir)", p.Opening),
                ("Toplam gelir", p.Income),
                ("Toplam gider", p.Expense),
                ("Kasadaki toplam para", p.CashInBox),
                ("Sonraki döneme devir (kasada kalır)", p.CarryOver),
                ("Paylaştırılacak", p.Distributable),
                ("Toplam bahşiş", p.Tips)
            };

            foreach (var s in p.Shares)
            {
                lines.Add(($"{s.Name} payı ({CashFormat.Percent(s.IncomeShare)})", s.FromIncome));
                lines.Add(($"{s.Name} bahşiş payı ({CashFormat.Percent(s.TipShare)})", s.FromTips));
                lines.Add(($"{s.Name.ToUpper(Turkish)} TOPLAM", s.Total));
            }

            WriteHeader(sheet, 3, ["DÖNEM ÖZETİ", "Tutar"], startColumn: 10);

            for (var i = 0; i < lines.Count; i++)
            {
                sheet.Cell(4 + i, 10).Value = lines[i].Label;
                Money(sheet.Cell(4 + i, 11), lines[i].Amount);

                if (lines[i].Label.Contains("TOPLAM", StringComparison.Ordinal) || lines[i].Label == "Paylaştırılacak")
                {
                    sheet.Range(4 + i, 10, 4 + i, 11).Style.Font.Bold = true;
                }
            }

            sheet.Cell(5 + lines.Count, 10).Value = "Paylaştırılacak = açılış + gelir − gider − devir. Bahşiş kasaya girmez.";
            sheet.Cell(5 + lines.Count, 10).Style.Font.Italic = true;

            sheet.Column(1).Width = 12;
            sheet.Column(2).Width = 34;
            sheet.Column(3).Width = 20;
            sheet.Column(4).Width = 13;
            sheet.Column(5).Width = 13;
            sheet.Column(6).Width = 13;
            sheet.Column(7).Width = 24;
            sheet.Column(8).Width = 16;
            sheet.Column(9).Width = 3;
            sheet.Column(10).Width = 38;
            sheet.Column(11).Width = 15;
            sheet.SheetView.FreezeRows(3);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void WriteHeader(IXLWorksheet sheet, int row, IReadOnlyList<string> titles, int startColumn = 1)
    {
        for (var i = 0; i < titles.Count; i++)
        {
            var cell = sheet.Cell(row, startColumn + i);
            cell.Value = titles[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#F3E1DC");
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        }
    }

    private static void Money(IXLCell cell, decimal amount)
    {
        cell.Value = (double)amount;
        cell.Style.NumberFormat.Format = MoneyFormat;
    }

    /// <summary>"2-8 Kas", "30 Kas-6 Ara"; Excel sayfa adı kurallarına uygun ve benzersiz.</summary>
    private static string SheetName(DateTime start, DateTime end, HashSet<string> used)
    {
        string Short(DateTime d) => d.ToString("MMM", Turkish).TrimEnd('.');
        var name = start.Month == end.Month && start.Year == end.Year
            ? $"{start.Day}-{end.Day} {Short(end)}"
            : $"{start.Day} {Short(start)}-{end.Day} {Short(end)}";

        if (start.Year != DateTime.Today.Year)
        {
            name += " " + start.Year;
        }

        name = Regex.Replace(name, @"[\[\]:*?/\\]", "");
        name = name.Length > 28 ? name[..28] : name;
        var unique = name;

        for (var i = 2; !used.Add(unique); i++)
        {
            unique = $"{name} ({i})";
        }

        return unique;
    }

    // ===================== İçe aktarma =====================

    private sealed class ParsedRow
    {
        public DateTime Date { get; set; }
        public CashEntryType Type { get; set; }
        public decimal Amount { get; set; }
        public string Description { get; set; } = "";
        public string? Category { get; set; }
    }

    private sealed class ParsedPeriod
    {
        public string Sheet { get; set; } = "";
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public decimal? Opening { get; set; }
        public List<ParsedRow> Rows { get; } = new();
    }

    private sealed class Parsed
    {
        public List<ParsedPeriod> Periods { get; } = new();
        public List<CashImportWarningDto> Warnings { get; } = new();
        public List<string> Errors { get; } = new();
        public List<CashShareholderDto> Shareholders { get; } = new();
        public decimal? CarryOver { get; set; }
    }

    public async Task<CashImportPreviewDto> PreviewAsync(Stream file, CashImportOptionsDto options)
    {
        var parsed = Parse(file, options);
        await CheckConflictsAsync(parsed);

        return new CashImportPreviewDto
        {
            Periods = parsed.Periods.Select(p => new CashImportPeriodDto
            {
                Sheet = p.Sheet,
                StartDate = p.Start,
                EndDate = p.End,
                Opening = p.Opening,
                Count = p.Rows.Count,
                Income = p.Rows.Where(r => r.Type == CashEntryType.Income).Sum(r => r.Amount),
                Expense = p.Rows.Where(r => r.Type == CashEntryType.Expense).Sum(r => r.Amount),
                Tips = p.Rows.Where(r => r.Type == CashEntryType.Tip).Sum(r => r.Amount),
                Categorized = p.Rows.Count(r => r.Category is not null)
            }).ToList(),
            Warnings = parsed.Warnings,
            Errors = parsed.Errors,
            Shareholders = parsed.Shareholders,
            CarryOver = parsed.CarryOver
        };
    }

    public async Task<OperationResultDto> ImportAsync(Stream file, CashImportOptionsDto options, CashActorDto actor)
    {
        if (!actor.IsAdmin)
        {
            return OperationResultDto.Fail("İçe aktarmayı yalnızca yönetici yapabilir.");
        }

        var parsed = Parse(file, options);
        await CheckConflictsAsync(parsed);

        if (parsed.Errors.Count > 0)
        {
            return OperationResultDto.Fail(parsed.Errors);
        }

        if (parsed.Periods.Count == 0)
        {
            return OperationResultDto.Fail("Dosyada aktarılacak dönem bulunamadı.");
        }

        var settings = await _cash.GetSettingsAsync();

        if (options.ApplySettings)
        {
            if (parsed.CarryOver is decimal carry)
            {
                settings.DefaultCarryOver = carry;
            }

            if (parsed.Shareholders.Count > 0)
            {
                foreach (var old in await _cash.GetShareholdersAsync())
                {
                    _cash.Remove(old);
                }

                for (var i = 0; i < parsed.Shareholders.Count; i++)
                {
                    _cash.Add(new CashShareholder
                    {
                        Name = parsed.Shareholders[i].Name,
                        IncomeShare = parsed.Shareholders[i].IncomeShare,
                        TipShare = parsed.Shareholders[i].TipShare,
                        SortOrder = i + 1
                    });
                }
            }

            await _cash.SaveAsync();
        }

        // Kategoriler hazır olsun (ilk kurulum)
        await _service.GetSettingsAsync();
        var categories = await _cash.GetCategoriesAsync();
        var shareholders = await _cash.GetShareholdersAsync();
        var carryOver = parsed.CarryOver ?? settings.DefaultCarryOver;
        var count = 0;

        foreach (var p in parsed.Periods)
        {
            var closes = options.ClosePastPeriods && p.End < CashService.WeekStart(DateTime.Today);
            var period = new CashPeriod
            {
                StartDate = p.Start,
                EndDate = p.End,
                OpeningOverride = p.Opening,
                CarryOver = carryOver,
                IsClosed = closes,
                ClosedAt = closes ? DateTime.Now : null,
                ClosedByUserId = closes ? actor.UserId : null,
                Note = $"Excel'den aktarıldı ({p.Sheet})",
                Shares = closes
                    ? shareholders.Select(s => new CashPeriodShare { Name = s.Name, IncomeShare = s.IncomeShare, TipShare = s.TipShare, SortOrder = s.SortOrder }).ToList()
                    : new List<CashPeriodShare>()
            };
            _cash.Add(period);

            _cash.AddRange(p.Rows.Select(r => new CashEntry
            {
                Date = r.Date,
                Type = r.Type,
                Amount = r.Amount,
                Description = r.Description,
                CategoryId = r.Category is null ? null : categories.FirstOrDefault(c => c.Type == r.Type && c.Name == r.Category)?.Id,
                CreatedByUserId = actor.UserId,
                Note = "Excel'den aktarıldı"
            }));

            count += p.Rows.Count;
        }

        _cash.Add(new CashLog
        {
            UserId = actor.UserId,
            Action = "içe aktardı",
            Summary = $"Excel'den {parsed.Periods.Count} dönem, {count} kayıt aktarıldı ({CashFormat.Range(parsed.Periods[0].Start, parsed.Periods[^1].End)})"
        });

        await _cash.SaveAsync();

        return OperationResultDto.Ok($"{parsed.Periods.Count} dönem ve {count} kayıt aktarıldı.");
    }

    private async Task CheckConflictsAsync(Parsed parsed)
    {
        foreach (var p in parsed.Periods)
        {
            if (await _cash.AnyPeriodOverlapsAsync(p.Start, p.End))
            {
                parsed.Errors.Add($"“{p.Sheet}” ({CashFormat.Range(p.Start, p.End)}) sitede zaten olan bir dönemle çakışıyor. "
                    + "Aynı dosya iki kez aktarılamaz; o dönemleri sitede düzelt ya da bu sayfayı dosyadan çıkar.");
            }
        }
    }

    private static Parsed Parse(Stream file, CashImportOptionsDto options)
    {
        var result = new Parsed();
        XLWorkbook workbook;

        try
        {
            workbook = new XLWorkbook(file);
        }
        catch (Exception)
        {
            result.Errors.Add("Dosya okunamadı. .xlsx biçiminde bir Excel dosyası seç.");
            return result;
        }

        using (workbook)
        {
            foreach (var sheet in workbook.Worksheets)
            {
                if (sheet.Name.Contains("ayar", StringComparison.OrdinalIgnoreCase))
                {
                    ReadSettings(sheet, result);
                    continue;
                }

                var period = ReadPeriod(sheet, result, options);

                if (period is not null && period.Rows.Count > 0)
                {
                    result.Periods.Add(period);
                }
            }
        }

        result.Periods.Sort((a, b) => a.Start.CompareTo(b.Start));

        for (var i = 1; i < result.Periods.Count; i++)
        {
            if (result.Periods[i].Start <= result.Periods[i - 1].End)
            {
                result.Errors.Add($"“{result.Periods[i - 1].Sheet}” ile “{result.Periods[i].Sheet}” sayfalarının tarihleri çakışıyor.");
            }
        }

        return result;
    }

    private static void ReadSettings(IXLWorksheet sheet, Parsed result)
    {
        var income = new List<(string Name, decimal? Share)>();
        var tips = new Dictionary<string, decimal?>();
        var last = sheet.LastRowUsed()?.RowNumber() ?? 0;

        for (var r = 1; r <= last; r++)
        {
            var label = Text(sheet.Cell(r, 1));
            var value = Number(sheet.Cell(r, 2));

            if (label.Length == 0)
            {
                continue;
            }

            var lower = label.ToLower(Turkish);
            var name = label.Split(" payı", 2)[0].Trim();

            if (lower.Contains("payı (gelir)"))
            {
                income.Add((name, value));
            }
            else if (lower.Contains("payı (bahşiş)"))
            {
                tips[name] = value;
            }
            else if (lower.Contains("devir") && value is decimal carry && carry >= 0)
            {
                result.CarryOver = carry;
            }
        }

        if (income.Count == 0)
        {
            return;
        }

        // "=1-B3" gibi formülü okunamayan son kişi: kalan oran
        static List<decimal> Fill(IEnumerable<decimal?> values)
        {
            var list = values.ToList();
            var missing = list.Count(v => v is null);
            var rest = 1 - list.Where(v => v is not null).Sum(v => v!.Value);
            return list.Select(v => v ?? (missing == 1 ? rest : 0)).ToList();
        }

        var incomeShares = Fill(income.Select(i => i.Share));
        var tipShares = Fill(income.Select(i => tips.GetValueOrDefault(i.Name, i.Share)));

        for (var i = 0; i < income.Count; i++)
        {
            result.Shareholders.Add(new CashShareholderDto { Name = income[i].Name, IncomeShare = incomeShares[i], TipShare = tipShares[i] });
        }
    }

    private static ParsedPeriod? ReadPeriod(IXLWorksheet sheet, Parsed result, CashImportOptionsDto options)
    {
        // Başlık satırı: "Tarih | Açıklama | Gelir | Bahşiş | Gider"
        var headerRow = 0;

        for (var r = 1; r <= 12 && headerRow == 0; r++)
        {
            if (Text(sheet.Cell(r, 1)).Equals("Tarih", StringComparison.OrdinalIgnoreCase))
            {
                headerRow = r;
            }
        }

        if (headerRow == 0)
        {
            return null;
        }

        int Column(string name)
        {
            for (var c = 1; c <= 8; c++)
            {
                if (Text(sheet.Cell(headerRow, c)).StartsWith(name, StringComparison.OrdinalIgnoreCase))
                {
                    return c;
                }
            }

            return 0;
        }

        var descCol = Column("Açıklama");
        var incomeCol = Column("Gelir");
        var tipCol = Column("Bahşiş");
        var expenseCol = Column("Gider");

        if (descCol == 0 || (incomeCol == 0 && expenseCol == 0))
        {
            result.Warnings.Add(new CashImportWarningDto { Sheet = sheet.Name, Row = headerRow, Message = "Açıklama/Gelir/Gider sütunları bulunamadı; sayfa atlandı." });
            return null;
        }

        var range = FindRange(sheet, headerRow);

        if (range is null)
        {
            result.Warnings.Add(new CashImportWarningDto { Sheet = sheet.Name, Row = 1, Message = "Başlıkta dönem tarihleri okunamadı (örn. “2 - 8 Kasım 2026”); sayfa atlandı." });
            return null;
        }

        var period = new ParsedPeriod { Sheet = sheet.Name, Start = range.Value.Start, End = range.Value.End };

        // Sağdaki özetteki "Kasa açılışı" elle yazılmış bir sayıysa (formül değilse) açılış olarak alınır
        for (var r = headerRow; r <= headerRow + 4; r++)
        {
            for (var c = 6; c <= 9; c++)
            {
                if (Text(sheet.Cell(r, c)).StartsWith("Kasa açılışı", StringComparison.OrdinalIgnoreCase)
                    && !sheet.Cell(r, c + 1).HasFormula && Number(sheet.Cell(r, c + 1)) is decimal opening)
                {
                    period.Opening = opening;
                }
            }
        }

        var last = sheet.LastRowUsed()?.RowNumber() ?? headerRow;

        for (var r = headerRow + 1; r <= last; r++)
        {
            var description = Text(sheet.Cell(r, descCol));
            var amounts = new List<(CashEntryType Type, decimal Amount)>();

            void Take(int col, CashEntryType type)
            {
                if (col > 0 && Number(sheet.Cell(r, col)) is decimal value && value > 0)
                {
                    amounts.Add((type, Math.Round(value, 2)));
                }
            }

            Take(incomeCol, CashEntryType.Income);
            Take(tipCol, CashEntryType.Tip);
            Take(expenseCol, CashEntryType.Expense);

            if (amounts.Count == 0)
            {
                if (description.Length > 0 && description != "-")
                {
                    Warn(result, sheet, r, $"“{description}” satırında tutar yok; atlandı.");
                }

                continue;
            }

            var dateCell = sheet.Cell(r, 1);
            var date = ReadDate(dateCell);
            DateTime day;

            if (date is null)
            {
                day = period.Start;
                var raw = Text(dateCell);
                Warn(result, sheet, r, raw.Length == 0 || raw == "-"
                    ? $"“{Short(description)}”: tarih yok → dönemin ilk günü ({period.Start:dd.MM.yyyy}) yazıldı."
                    : $"“{Short(description)}”: tarih “{raw}” anlaşılamadı → dönemin ilk günü ({period.Start:dd.MM.yyyy}) yazıldı.");
            }
            else if (date.Value < period.Start || date.Value > period.End)
            {
                day = period.Start;
                Warn(result, sheet, r, $"“{Short(description)}”: tarih {date:dd.MM.yyyy} dönemin dışında → {period.Start:dd.MM.yyyy} yazıldı.");
            }
            else
            {
                day = date.Value;
            }

            if (description.Length == 0 || description == "-")
            {
                Warn(result, sheet, r, $"{amounts[0].Amount:0.##} TL: açıklama yok → “(açıklamasız)” yazıldı.");
                description = "(açıklamasız)";
            }

            description = Regex.Replace(description.Trim().TrimStart(',', '.', ' '), @"\s+", " ");
            description = description.Length > 200 ? description[..200] : description;

            foreach (var (type, amount) in amounts)
            {
                var finalType = type;

                if (type == CashEntryType.Income && options.TipsFromIncome && description.Contains("bahşiş", StringComparison.CurrentCultureIgnoreCase))
                {
                    finalType = CashEntryType.Tip;
                    Warn(result, sheet, r, $"“{description}” {amount:0.##} TL gelir sütunundaydı → bahşiş sayıldı.");
                }

                period.Rows.Add(new ParsedRow
                {
                    Date = day,
                    Type = finalType,
                    Amount = amount,
                    Description = description,
                    Category = options.GuessCategories ? GuessCategory(finalType, description) : null
                });
            }
        }

        return period;
    }

    /// <summary>Başlıktaki "… | 1 Ekim - 1 Kasım 2026" ya da "2 - 8 Kasım 2026".</summary>
    private static (DateTime Start, DateTime End)? FindRange(IXLWorksheet sheet, int headerRow)
    {
        for (var r = 1; r < headerRow; r++)
        {
            var text = Text(sheet.Cell(r, 1));
            var match = RangePattern().Match(text.Contains('|') ? text[(text.LastIndexOf('|') + 1)..] : text);

            if (!match.Success)
            {
                continue;
            }

            var endMonth = MonthOf(match.Groups["m2"].Value);
            var startMonth = match.Groups["m1"].Success && match.Groups["m1"].Value.Length > 0 ? MonthOf(match.Groups["m1"].Value) : endMonth;

            if (endMonth == 0 || startMonth == 0)
            {
                continue;
            }

            var endYear = int.Parse(match.Groups["y2"].Value);
            var startYear = match.Groups["y1"].Success && match.Groups["y1"].Value.Length > 0
                ? int.Parse(match.Groups["y1"].Value)
                : startMonth > endMonth ? endYear - 1 : endYear;

            try
            {
                var start = new DateTime(startYear, startMonth, int.Parse(match.Groups["d1"].Value));
                var end = new DateTime(endYear, endMonth, int.Parse(match.Groups["d2"].Value));
                return end >= start ? (start, end) : null;
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        return null;
    }

    private static int MonthOf(string name)
    {
        var lower = name.Trim().ToLower(Turkish);
        return Array.FindIndex(Months, m => m == lower || (lower.Length >= 3 && m.StartsWith(lower))) + 1;
    }

    private static string? GuessCategory(CashEntryType type, string description)
    {
        if (type == CashEntryType.Tip)
        {
            return null;
        }

        var lower = description.ToLower(Turkish);
        return CategoryHints.FirstOrDefault(h => h.Type == type && h.Words.Any(w => lower.Contains(w))).Category;
    }

    private static void Warn(Parsed result, IXLWorksheet sheet, int row, string message) =>
        result.Warnings.Add(new CashImportWarningDto { Sheet = sheet.Name, Row = row, Message = message });

    private static string Short(string text) => text.Length > 40 ? text[..40] + "…" : text;

    private static XLCellValue? Value(IXLCell cell)
    {
        try
        {
            return cell.Value;
        }
        catch (Exception)
        {
            return null; // hesaplanamayan formül
        }
    }

    private static string Text(IXLCell cell)
    {
        var value = Value(cell);

        if (value is not XLCellValue v || v.IsBlank)
        {
            return "";
        }

        if (v.IsText)
        {
            return v.GetText().Trim();
        }

        try
        {
            return cell.GetFormattedString().Trim();
        }
        catch (Exception)
        {
            return "";
        }
    }

    private static decimal? Number(IXLCell cell)
    {
        var value = Value(cell);

        if (value is not XLCellValue v || v.IsBlank)
        {
            return null;
        }

        if (v.IsNumber)
        {
            return (decimal)v.GetNumber();
        }

        return v.IsText && CashFormat.TryParseAmount(v.GetText(), out var amount) ? amount : null;
    }

    private static DateTime? ReadDate(IXLCell cell)
    {
        var value = Value(cell);

        if (value is not XLCellValue v || v.IsBlank)
        {
            return null;
        }

        DateTime? date = null;

        if (v.IsDateTime)
        {
            date = v.GetDateTime().Date;
        }
        else if (v.IsNumber && v.GetNumber() is > 40000 and < 60000)
        {
            date = DateTime.FromOADate(v.GetNumber()).Date;
        }
        else if (v.IsText && DateTime.TryParseExact(
                     // "31,10,2026," ya da "31/10/2026" gibi yazımlar da okunsun
                     Regex.Replace(v.GetText().Trim(), @"[,/\s]+", ".").Trim('.'),
                     ["dd.MM.yyyy", "d.M.yyyy", "dd.MM.yy", "d.M.yy"],
                     Turkish, DateTimeStyles.None, out var parsed))
        {
            date = parsed.Date;
        }

        return date is DateTime d && d.Year >= 2020 && d <= DateTime.Today.AddDays(1) ? d : null;
    }

    [GeneratedRegex(@"(?<d1>\d{1,2})\s*(?<m1>\p{L}+)?\s*(?<y1>\d{4})?\s*[-–]\s*(?<d2>\d{1,2})\s*(?<m2>\p{L}+)\s*(?<y2>\d{4})")]
    private static partial Regex RangePattern();
}
