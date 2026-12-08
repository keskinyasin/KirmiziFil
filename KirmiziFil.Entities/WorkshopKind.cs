namespace KirmiziFil.Entities;

/// <summary>
/// Atölye altyapısını paylaşan içerik türleri. Kurslar ayrı bölümde görünür ama kayıt,
/// bekleme listesi, onay ve iptal kuralları atölyelerle ortaktır.
/// </summary>
public enum WorkshopKind
{
    Workshop = 0,
    Course = 1
}

/// <summary>Kurs seviyesi.</summary>
public enum CourseLevel
{
    AllLevels,
    Beginner,
    Intermediate,
    Advanced
}

public static class CourseLevels
{
    public static string Name(CourseLevel level) => level switch
    {
        CourseLevel.Beginner => "Başlangıç",
        CourseLevel.Intermediate => "Orta",
        CourseLevel.Advanced => "İleri",
        _ => "Her seviye"
    };
}
