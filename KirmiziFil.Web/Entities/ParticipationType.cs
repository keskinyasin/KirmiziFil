namespace KirmiziFil.Web.Entities;

/// <summary>Bir etkinliğe nasıl katılınacağı.</summary>
public enum ParticipationType
{
    /// <summary>Kayıt gerekmez; isteyen gelir.</summary>
    None,

    /// <summary>"Katılacağım" bildirimi; kontenjan yok.</summary>
    Rsvp,

    /// <summary>Kontenjanlı kayıt; dolunca bekleme listesi.</summary>
    Registration
}
