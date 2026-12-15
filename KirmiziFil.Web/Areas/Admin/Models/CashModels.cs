using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Web.Areas.Admin.Models;

/// <summary>Hızlı ekleme ve düzenleme formu.</summary>
public class CashEntryFormModel
{
    public CashEntryType Type { get; set; } = CashEntryType.Income;

    /// <summary>"85", "1.250,50" gibi; CashFormat.TryParseAmount ile okunur.</summary>
    [StringLength(20)]
    public string? Amount { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;

    [StringLength(200, ErrorMessage = "En fazla {1} karakter.")]
    public string? Description { get; set; }

    public int? CategoryId { get; set; }

    [StringLength(500, ErrorMessage = "En fazla {1} karakter.")]
    public string? Note { get; set; }

    public static CashEntryFormModel FromDto(CashEntryDto e) => new()
    {
        Type = e.Type,
        Amount = CashFormat.Input(e.Amount),
        Date = e.Date,
        Description = e.Description,
        CategoryId = e.CategoryId,
        Note = e.Note
    };

    public CashEntryEditDto ToDto(decimal amount) => new()
    {
        Type = Type,
        Amount = amount,
        Date = Date,
        Description = Description ?? "",
        CategoryId = Type == CashEntryType.Tip ? null : CategoryId,
        Note = Note
    };
}

public class CashIndexViewModel
{
    public CashPeriodPageDto Page { get; set; } = new();
    public CashEntryFormModel Form { get; set; } = new();
    public bool IsAdmin { get; set; }
    public bool CanWrite { get; set; }

    /// <summary>Hata sonrası hızlı ekleme formu açık gelsin.</summary>
    public bool HasFormErrors { get; set; }

    /// <summary>Google tablo bağlantısı ayarlı mı ve son durumu.</summary>
    public bool SheetEnabled { get; set; }
    public KirmiziFil.Business.Cash.CashSheetStatus? SheetStatus { get; set; }
}

public class CashEntryEditViewModel
{
    public int Id { get; set; }
    public CashEntryDto Entry { get; set; } = new();
    public CashEntryFormModel Form { get; set; } = new();
    public List<CashCategoryDto> Categories { get; set; } = new();
    public int? PeriodId { get; set; }
    public bool CanEdit { get; set; }
}

public class CashStatsViewModel
{
    public CashStatsDto Stats { get; set; } = new();

    /// <summary>Seçili aralık: "bu-ay", "3-ay", "bu-yil", "tumu".</summary>
    public string Range { get; set; } = "3-ay";
    public bool IsAdmin { get; set; }

    public static readonly IReadOnlyList<(string Key, string Name)> Ranges =
    [
        ("bu-ay", "Bu ay"),
        ("3-ay", "Son 3 ay"),
        ("bu-yil", "Bu yıl"),
        ("tumu", "Tümü")
    ];
}

public class CashShareholderFormRow
{
    [StringLength(60)]
    public string? Name { get; set; }

    /// <summary>Yüzde, örn. "25".</summary>
    public string? IncomePercent { get; set; }
    public string? TipPercent { get; set; }
}

public class CashSettingsViewModel
{
    public CashSettingsDto Settings { get; set; } = new();
    public string? DefaultCarryOver { get; set; }
    public List<CashShareholderFormRow> Rows { get; set; } = new();
}

public class CashImportViewModel
{
    /// <summary>Yüklenen dosyanın geçici adı (App_Data/cash-import/{Token}.xlsx).</summary>
    public string? Token { get; set; }
    public string? FileName { get; set; }
    public CashImportPreviewDto? Preview { get; set; }
    public CashImportOptionsDto Options { get; set; } = new();
}

/// <summary>_CashEntryFields: tür, tutar, açıklama, kategori, tarih, not.</summary>
public class CashEntryFieldsViewModel
{
    public CashEntryFormModel Form { get; set; } = new();
    public List<CashCategoryDto> Categories { get; set; } = new();
    public List<string> Suggestions { get; set; } = new();

    /// <summary>Tarih seçimi bu aralıkla sınırlı (boşsa serbest).</summary>
    public DateTime? MinDate { get; set; }
    public DateTime? MaxDate { get; set; }
}

/// <summary>Haftalık toplu girişte bir satır (Excel'deki gibi): tarih, açıklama, gelir, bahşiş, gider.</summary>
public class CashBatchRow
{
    public DateTime? Date { get; set; }

    [StringLength(200)]
    public string? Description { get; set; }

    [StringLength(20)]
    public string? Income { get; set; }

    [StringLength(20)]
    public string? Tip { get; set; }

    [StringLength(20)]
    public string? Expense { get; set; }

    public int? CategoryId { get; set; }

    public bool IsEmpty => string.IsNullOrWhiteSpace(Income) && string.IsNullOrWhiteSpace(Tip) && string.IsNullOrWhiteSpace(Expense)
        && string.IsNullOrWhiteSpace(Description);
}

public class CashBatchViewModel
{
    public CashPeriodSummaryDto Period { get; set; } = new();
    public List<CashCategoryDto> Categories { get; set; } = new();
    public List<string> Suggestions { get; set; } = new();
    public List<CashBatchRow> Rows { get; set; } = new();

    /// <summary>Başta gösterilecek boş satır sayısı.</summary>
    public const int DefaultRows = 15;
}
