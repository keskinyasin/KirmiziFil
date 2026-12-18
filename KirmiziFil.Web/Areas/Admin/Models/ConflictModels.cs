using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

/// <summary>Düzenleme formunda "aynı saatte başka buluşma var" uyarısı.</summary>
public class ConflictPanelViewModel
{
    public IReadOnlyList<CalendarConflictDto> Items { get; set; } = Array.Empty<CalendarConflictDto>();

    /// <summary>
    /// Kaydetme bu yüzden durdu mu? true: kutu işaretlenmeden kaydedilmez.
    /// false: sayfa açılırken bilgi (zaten bilinen çakışma; kutu işaretli gelir).
    /// </summary>
    public bool Blocking { get; set; }

    /// <summary>Durdurulan kaydetme düğmesi (Güncelle / Yayınla / Taslak): "Yine de kaydet" aynısını yapar.</summary>
    public ContentSaveAction? PendingAction { get; set; }

    /// <summary>Kursta "ders", atölyede "buluşma".</summary>
    public string LessonNoun { get; set; } = "buluşma";

    /// <summary>Kutu işaretlenince gönderilecek değer: bu çakışmaların anahtarları.</summary>
    public string Keys => string.Join(",", Items.Select(Key));

    public static string Key(CalendarConflictDto c) => $"{c.AdminPath}/{c.Start:yyyyMMddHHmm}";

    /// <summary>
    /// Çakışma uyarısı gerekiyor mu? Yoksa null. blocking: kaydederken (onaylanmamış çakışma varsa durdurur);
    /// değilse sayfa açılırken bilgi.
    /// </summary>
    public static ConflictPanelViewModel? For(IReadOnlyList<CalendarConflictDto> items, string? acknowledged, bool blocking, string lessonNoun)
    {
        if (items.Count == 0)
        {
            return null;
        }

        var known = (acknowledged ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();

        if (blocking && items.All(i => known.Contains(Key(i))))
        {
            return null; // hepsi daha önce onaylanmış
        }

        return new ConflictPanelViewModel { Items = items, Blocking = blocking, LessonNoun = lessonNoun };
    }
}
