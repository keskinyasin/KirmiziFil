using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

/// <summary>Atölye ve etkinlik kayıtlarının panelden yönetimi.</summary>
public interface IRegistrationAdminService
{
    Task<RegistrationListDto?> GetListAsync(RegistrationTarget target, int id);

    Task<OperationResultDto> AddAsync(RegistrationTarget target, int id, ManualRegistrationDto dto);

    /// <summary>
    /// Kaydı iptal eder; onaylı bir yer boşaldıysa bekleme listesinden sıradakini alır.
    /// Kişiye e-posta gider. byVisitor: ziyaretçi kendisi "Kayıtlarım"dan iptal etti (yöneticilere bildirim).
    /// </summary>
    Task<OperationResultDto> CancelAsync(RegistrationTarget target, int id, int registrationId, bool byVisitor = false);

    /// <summary>İptal edilmiş kaydı geri alır (yer varsa onaylı, yoksa bekleme listesine).</summary>
    Task<OperationResultDto> RestoreAsync(RegistrationTarget target, int id, int registrationId);

    /// <summary>Bekleme listesindeki kaydı onaylar. Yer yoksa yalnızca overCapacity ile.</summary>
    Task<OperationResultDto> ConfirmAsync(RegistrationTarget target, int id, int registrationId, bool overCapacity);

    /// <summary>Rezervasyon ücreti: paid true "Ödendi" (kişiye onay e-postası), false işareti kaldırır (süre yeniden başlar).</summary>
    Task<OperationResultDto> SetPaidAsync(RegistrationTarget target, int id, int registrationId, bool paid);

    /// <summary>Süresinde ödenmeyen rezervasyonu iptal eder, kişiye haber verir ve sıradakini bekleme listesinden alır.</summary>
    Task<OperationResultDto> CancelForNonPaymentAsync(RegistrationTarget target, int id, int registrationId);

    Task<OperationResultDto> SetAttendanceAsync(RegistrationTarget target, int id, int registrationId, bool? attended);

    /// <summary>Atölye/etkinliği iptal eder; onaylı ve bekleme listesindekilere mesajı e-postayla gönderir.</summary>
    Task<OperationResultDto> CancelActivityAsync(RegistrationTarget target, int id, string message);

    /// <summary>Yanlışlıkla yapılan iptali geri alır (bildirim gönderilmez).</summary>
    Task<OperationResultDto> UndoCancelActivityAsync(RegistrationTarget target, int id);

    /// <summary>Asgari sayıya ulaşılmasa da "Yine de yap".</summary>
    Task<OperationResultDto> GoAheadAsync(RegistrationTarget target, int id);

    /// <summary>İptal e-postası için hazır metin.</summary>
    string DefaultCancellationMessage(RegistrationListDto list);
}
