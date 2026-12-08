using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

/// <summary>Kurslarda ders ders yoklama, devam oranı ve katılım sertifikası.</summary>
public interface ICourseAttendanceService
{
    /// <summary>Kurs yoksa ya da bir atölyeyse null.</summary>
    Task<CourseAttendanceDto?> GetAsync(int courseId);

    /// <summary>attended: true geldi, false gelmedi, null işareti kaldır.</summary>
    Task<OperationResultDto> SetAsync(int courseId, int registrationId, int sessionId, bool? attended);

    /// <summary>Sertifikaya hak kazananlar (registrationId verilirse yalnızca o kişi).</summary>
    Task<(IReadOnlyList<CertificateDto> Certificates, string? Error)> GetCertificatesAsync(int courseId, int? registrationId = null);
}
