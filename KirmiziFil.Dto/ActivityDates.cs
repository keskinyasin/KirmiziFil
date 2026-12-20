using System.Globalization;

namespace KirmiziFil.Dto;

/// <summary>
/// Atölye, kurs ve etkinlik tarihleri sitede ve paylaşımlarda aynı biçimde:
/// gün(ler) bir satırda ("9 / 16 / 23 / 30 Ocak Cumartesi"), saat ayrı satırda ("Saat: 12.00–15.00").
/// </summary>
public static class ActivityDates
{
    private static readonly CultureInfo Turkish = new("tr-TR");
    private static readonly CultureInfo English = new("en-GB");

    /// <summary>TR: "9 Ocak Cumartesi" · EN: "Saturday 9 January".</summary>
    public static string Day(DateTime day, bool english) =>
        english ? day.ToString("dddd d MMMM", English) : day.ToString("d MMMM dddd", Turkish);

    /// <summary>
    /// TR: "9 / 16 / 23 / 30 Ocak Cumartesi" (ay değişirse "26 Aralık, 2 / 9 Ocak Cumartesi").
    /// EN: "Saturdays 9 / 16 / 23 / 30 January". Günlerin hepsi aynı haftanın günüyse gün adı eklenir.
    /// </summary>
    public static string Days(IReadOnlyList<DateTime> starts, bool english)
    {
        if (starts.Count == 0)
        {
            return "";
        }

        if (starts.Count == 1)
        {
            return Day(starts[0], english);
        }

        var culture = english ? English : Turkish;
        var months = starts
            .OrderBy(d => d)
            .GroupBy(d => (d.Year, d.Month))
            .Select(g => string.Join(" / ", g.Select(d => d.Day)) + " " + g.First().ToString("MMMM", culture));

        var text = string.Join(", ", months);

        if (!starts.All(d => d.DayOfWeek == starts[0].DayOfWeek))
        {
            return text;
        }

        return english ? $"{starts[0].ToString("dddd", English)}s {text}" : $"{text} {starts[0].ToString("dddd", Turkish)}";
    }

    /// <summary>TR "Saat: 12.00–15.00" · EN "Time: 12.00–15.00"; oturumlar farklı saatlerdeyse ilk oturumun saati.</summary>
    public static string Times(IReadOnlyList<(DateTime Start, DateTime? End)> sessions, bool english)
    {
        if (sessions.Count == 0)
        {
            return "";
        }

        var (start, end) = sessions[0];
        var prefix = english ? "Time" : "Saat";
        var text = end is DateTime e && e.Date == start.Date
            ? $"{prefix}: {start:HH\\.mm}–{e:HH\\.mm}"
            : $"{prefix}: {start:HH\\.mm}";

        var same = sessions.All(s => s.Start.TimeOfDay == start.TimeOfDay && s.End?.TimeOfDay == end?.TimeOfDay);
        return same || sessions.Count == 1 ? text : text + (english ? " (first lesson)" : " (ilk ders)");
    }

    /// <summary>Kurs seviyesi açıkça: "Başlangıç seviyesi", "Her seviyeye uygun" · EN "Beginner level", "All levels welcome".</summary>
    public static string Level(KirmiziFil.Entities.CourseLevel? level, bool english) => (level ?? KirmiziFil.Entities.CourseLevel.AllLevels) switch
    {
        KirmiziFil.Entities.CourseLevel.Beginner => english ? "Beginner level" : "Başlangıç seviyesi",
        KirmiziFil.Entities.CourseLevel.Intermediate => english ? "Intermediate level" : "Orta seviye",
        KirmiziFil.Entities.CourseLevel.Advanced => english ? "Advanced level" : "İleri seviye",
        _ => english ? "All levels welcome" : "Her seviyeye uygun"
    };
}
