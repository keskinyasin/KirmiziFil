namespace KirmiziFil.DataAccess.Repositories;

/// <summary>Bir atölye/etkinliğin onaylı ve bekleme listesindeki kayıt sayısı.</summary>
public readonly record struct RegistrationCounts(int Confirmed, int Waitlisted);
