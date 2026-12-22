namespace KirmiziFil.Entities;

/// <summary>Kasa kaydının türü. Bahşiş kasaya girmez; ayrıca paylaştırılır.</summary>
public enum CashEntryType
{
    Income = 1,
    Expense = 2,
    Tip = 3
}

/// <summary>Kasadaki tek bir hareket: gelir, gider ya da bahşiş.</summary>
public class CashEntry : BaseEntity
{
    /// <summary>İşlemin günü (saat tutulmaz).</summary>
    public DateTime Date { get; set; }

    public CashEntryType Type { get; set; }

    /// <summary>Her zaman pozitif; türü gelir mi gider mi olduğunu söyler.</summary>
    public decimal Amount { get; set; }

    public string Description { get; set; } = "";

    public int? CategoryId { get; set; }
    public CashCategory? Category { get; set; }

    public string? Note { get; set; }

    /// <summary>0: Google tablodan geldi (kişi yok).</summary>
    public int CreatedByUserId { get; set; }
    public int? UpdatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Google tabloyla son eşitlemedeki hali (tarih, tür, tutar, açıklama özeti). Hangi tarafın değiştiğini anlamak için:
    /// tablodaki satır bundan farklıysa tablo, kayıt farklıysa panel değişmiştir. Hiç eşitlenmediyse boş.
    /// </summary>
    public string? SheetHash { get; set; }
}

/// <summary>Gelir ya da gider kategorisi (istatistik için; isteğe bağlı).</summary>
public class CashCategory : BaseEntity
{
    public string Name { get; set; } = "";

    /// <summary>Income ya da Expense (bahşişin kategorisi yok).</summary>
    public CashEntryType Type { get; set; }

    public int SortOrder { get; set; }

    /// <summary>Arşivlenen kategori yeni kayıtta seçilemez; eski kayıtlarda görünür.</summary>
    public bool IsArchived { get; set; }
}

/// <summary>
/// Hesap dönemi (normalde Pazartesi–Pazar). Açılış önceki dönemin devridir; dönem sonunda
/// "devir" kasada kalır, gerisi paylaştırılır. Kapatılan dönemi yalnızca yönetici değiştirir.
/// </summary>
public class CashPeriod : BaseEntity
{
    public DateTime StartDate { get; set; }

    /// <summary>Son gün (dahil).</summary>
    public DateTime EndDate { get; set; }

    /// <summary>Boşsa açılış önceki dönemin devridir (ilk dönemde 0).</summary>
    public decimal? OpeningOverride { get; set; }

    /// <summary>Dönem sonunda kasada bırakılıp sonraki döneme devreden tutar.</summary>
    public decimal CarryOver { get; set; }

    public bool IsClosed { get; set; }
    public DateTime? ClosedAt { get; set; }
    public int? ClosedByUserId { get; set; }

    public string? Note { get; set; }

    /// <summary>Kapatılırken o anki pay oranları (ayarlar sonradan değişse de eski paylar değişmez).</summary>
    public List<CashPeriodShare> Shares { get; set; } = new();
}

public class CashPeriodShare
{
    public int Id { get; set; }
    public int PeriodId { get; set; }
    public string Name { get; set; } = "";

    /// <summary>0–1 arası oran.</summary>
    public decimal IncomeShare { get; set; }
    public decimal TipShare { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>Paylaştırılan tutardan pay alan kişi (ayarlar).</summary>
public class CashShareholder
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal IncomeShare { get; set; }
    public decimal TipShare { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>Kasa ayarları (tek satır).</summary>
public class CashSettings
{
    public int Id { get; set; }

    /// <summary>Yeni dönemlerde kasada bırakılacak devir tutarı.</summary>
    public decimal DefaultCarryOver { get; set; } = 1000;
}

/// <summary>Kasa değişiklik geçmişi: kim, ne zaman, ne yaptı.</summary>
public class CashLog : BaseEntity
{
    public int? EntryId { get; set; }
    public int? PeriodId { get; set; }
    public int UserId { get; set; }

    /// <summary>"ekledi", "değiştirdi", "sildi", "kapattı", "açtı", "içe aktardı"…</summary>
    public string Action { get; set; } = "";

    public string Summary { get; set; } = "";
}
