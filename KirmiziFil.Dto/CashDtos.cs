using System.Globalization;
using System.Text.RegularExpressions;
using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

/// <summary>Kasada işlemi yapan kişi ve yetkisi.</summary>
public class CashActorDto
{
    public int UserId { get; init; }
    public bool IsAdmin { get; init; }
    public bool CanWrite { get; init; }

    /// <summary>Pay dağılımını yalnızca yönetici görür.</summary>
    public bool CanSeeShares => IsAdmin;
}

public class CashEntryDto
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public CashEntryType Type { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = "";
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? Note { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CashEntryEditDto
{
    public DateTime Date { get; set; }
    public CashEntryType Type { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = "";
    public int? CategoryId { get; set; }
    public string? Note { get; set; }
}

public class CashShareDto
{
    public string Name { get; set; } = "";
    public decimal IncomeShare { get; set; }
    public decimal TipShare { get; set; }
    public decimal FromIncome { get; set; }
    public decimal FromTips { get; set; }
    public decimal Total => FromIncome + FromTips;
}

/// <summary>Bir dönemin hesabı.</summary>
public class CashPeriodSummaryDto
{
    public int Id { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsClosed { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
    public string? Note { get; set; }

    /// <summary>Dönem başında kasadaki para (önceki dönemin devri).</summary>
    public decimal Opening { get; set; }
    public decimal Income { get; set; }
    public decimal Expense { get; set; }

    /// <summary>Bahşiş kasaya girmez.</summary>
    public decimal Tips { get; set; }

    /// <summary>Kasadaki toplam para = açılış + gelir − gider.</summary>
    public decimal CashInBox => Opening + Income - Expense;

    /// <summary>Kasada bırakılıp sonraki döneme devreden.</summary>
    public decimal CarryOver { get; set; }

    /// <summary>Paylaştırılacak = kasadaki para − devir.</summary>
    public decimal Distributable => CashInBox - CarryOver;

    public int EntryCount { get; set; }

    /// <summary>Pay dağılımı (yalnızca yöneticiye doldurulur).</summary>
    public List<CashShareDto> Shares { get; set; } = new();

    public bool IsCurrent => StartDate.Date <= DateTime.Today && EndDate.Date >= DateTime.Today;

    public string Label => CashFormat.Range(StartDate, EndDate);
}

public class CashCategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public CashEntryType Type { get; set; }
    public bool IsArchived { get; set; }
}

public class CashLogDto
{
    public DateTime At { get; set; }
    public string UserName { get; set; } = "";
    public string Action { get; set; } = "";
    public string Summary { get; set; } = "";
}

/// <summary>Kasa ekranı: bir dönem, kayıtları ve hızlı ekleme için gerekenler.</summary>
public class CashPeriodPageDto
{
    public CashPeriodSummaryDto Period { get; set; } = new();
    public List<CashEntryDto> Entries { get; set; } = new();
    public int? PreviousId { get; set; }
    public int? NextId { get; set; }

    /// <summary>Bu kullanıcı bu dönemde kayıt ekleyip düzeltebilir mi?</summary>
    public bool CanEdit { get; set; }

    public List<CashCategoryDto> Categories { get; set; } = new();
    public List<string> RecentDescriptions { get; set; } = new();

    /// <summary>Dönemin değişiklik geçmişi (yalnızca yöneticiye).</summary>
    public List<CashLogDto> Logs { get; set; } = new();
}

public class CashShareholderDto
{
    public string Name { get; set; } = "";

    /// <summary>0–1 arası oran.</summary>
    public decimal IncomeShare { get; set; }
    public decimal TipShare { get; set; }
}

public class CashSettingsDto
{
    public decimal DefaultCarryOver { get; set; }
    public List<CashShareholderDto> Shareholders { get; set; } = new();
    public List<CashCategoryDto> Categories { get; set; } = new();
}

public record CashAmountRow(string Name, decimal Amount, int Count);

public record CashMonthRow(DateTime Month, decimal Income, decimal Expense, decimal Tips)
{
    public decimal Net => Income - Expense;
}

public class CashStatsDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
    public decimal Tips { get; set; }
    public decimal Net => Income - Expense;
    public int EntryCount { get; set; }
    public List<CashPeriodSummaryDto> Periods { get; set; } = new();
    public List<CashAmountRow> IncomeByCategory { get; set; } = new();
    public List<CashAmountRow> ExpenseByCategory { get; set; } = new();
    public List<CashAmountRow> TopIncomeItems { get; set; } = new();
    public List<CashMonthRow> Months { get; set; } = new();

    /// <summary>Kişi başına toplam pay (yalnızca yöneticiye).</summary>
    public List<CashAmountRow> ShareTotals { get; set; } = new();
}

// ---------------- Excel'den içe aktarma ----------------

public class CashImportWarningDto
{
    public string Sheet { get; set; } = "";
    public int Row { get; set; }
    public string Message { get; set; } = "";
}

public class CashImportPeriodDto
{
    public string Sheet { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal? Opening { get; set; }
    public int Count { get; set; }
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
    public decimal Tips { get; set; }
    public int Categorized { get; set; }
    public string Label => CashFormat.Range(StartDate, EndDate);
}

public class CashImportPreviewDto
{
    public List<CashImportPeriodDto> Periods { get; set; } = new();
    public List<CashImportWarningDto> Warnings { get; set; } = new();

    /// <summary>Aktarmayı engelleyen sorunlar (örn. dönemler sitede zaten var).</summary>
    public List<string> Errors { get; set; } = new();

    public List<CashShareholderDto> Shareholders { get; set; } = new();
    public decimal? CarryOver { get; set; }
    public int TotalRows => Periods.Sum(p => p.Count);
}

public class CashImportOptionsDto
{
    /// <summary>Açıklamasında "bahşiş" geçen gelir satırları bahşiş sayılsın.</summary>
    public bool TipsFromIncome { get; set; } = true;

    /// <summary>Bugünden önce biten dönemler kapatılsın.</summary>
    public bool ClosePastPeriods { get; set; } = true;

    /// <summary>Excel'deki pay oranları ve devir ayarlara yazılsın.</summary>
    public bool ApplySettings { get; set; } = true;

    /// <summary>Açıklamadan kategori tahmin edilsin.</summary>
    public bool GuessCategories { get; set; } = true;
}

/// <summary>Kasa tutarları: biçimleme ve "1.250,50" gibi yazımları okuma.</summary>
public static class CashFormat
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    public static string Money(decimal amount) =>
        amount.ToString(amount % 1 == 0 ? "#,##0" : "#,##0.00", Turkish) + " ₺";

    public static string Percent(decimal share) => "%" + (share * 100).ToString("0.##", Turkish);

    public static string Date(DateTime date) => date.ToString("d MMMM yyyy", Turkish);

    public static string ShortDate(DateTime date) => date.ToString("d MMM ddd", Turkish);

    /// <summary>"2 – 8 Kasım 2026", "30 Kasım – 6 Aralık 2026", "28 Aralık 2026 – 3 Ocak 2027".</summary>
    public static string Range(DateTime start, DateTime end)
    {
        if (start.Year != end.Year)
        {
            return $"{start.ToString("d MMMM yyyy", Turkish)} – {end.ToString("d MMMM yyyy", Turkish)}";
        }

        return start.Month == end.Month
            ? $"{start.Day} – {end.ToString("d MMMM yyyy", Turkish)}"
            : $"{start.ToString("d MMMM", Turkish)} – {end.ToString("d MMMM yyyy", Turkish)}";
    }

    public static string TypeName(CashEntryType type) => type switch
    {
        CashEntryType.Income => "Gelir",
        CashEntryType.Expense => "Gider",
        CashEntryType.Tip => "Bahşiş",
        _ => type.ToString()
    };

    /// <summary>
    /// "85", "85,50", "1.250", "1.250,50", "1250.5", "₺ 300" → sayı. Hem nokta hem virgül varsa nokta binliktir;
    /// yalnızca nokta varsa ve 3'lü gruplar halindeyse ("1.250") binlik, değilse ondalık sayılır.
    /// </summary>
    public static bool TryParseAmount(string? text, out decimal amount)
    {
        amount = 0;
        var s = (text ?? "").Replace("₺", "").Replace("TL", "", StringComparison.OrdinalIgnoreCase).Replace(" ", "").Replace(" ", "").Trim();

        if (s.Length == 0)
        {
            return false;
        }

        if (s.Contains(',') && s.Contains('.'))
        {
            s = s.Replace(".", "").Replace(',', '.');
        }
        else if (s.Contains(','))
        {
            s = s.Replace(',', '.');
        }
        else if (Regex.IsMatch(s, @"^\d{1,3}(\.\d{3})+$"))
        {
            s = s.Replace(".", "");
        }

        if (!decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) || value <= 0 || value > 10_000_000)
        {
            return false;
        }

        amount = Math.Round(value, 2);
        return true;
    }

    /// <summary>Formda gösterilecek yazım: "1250,5".</summary>
    public static string Input(decimal amount) => amount.ToString("0.##", Turkish);
}
