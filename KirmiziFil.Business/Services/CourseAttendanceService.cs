using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public class CourseAttendanceService : ICourseAttendanceService
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    private readonly IWorkshopRepository _workshops;

    public CourseAttendanceService(IWorkshopRepository workshops)
    {
        _workshops = workshops;
    }

    public async Task<CourseAttendanceDto?> GetAsync(int courseId)
    {
        var course = await _workshops.GetByIdAsync(courseId);

        if (course is null || course.Kind != WorkshopKind.Course)
        {
            return null;
        }

        var lessons = course.Sessions.OrderBy(s => s.StartDate).ToList();
        var registrations = (await _workshops.GetRegistrationsAsync(courseId))
            .Where(r => r.Status == RegistrationStatus.Confirmed)
            .OrderBy(r => r.FullName, StringComparer.Create(Turkish, true))
            .ToList();
        var marks = await _workshops.GetSessionAttendanceAsync(courseId);
        var lessonIds = lessons.Select(l => l.Id).ToHashSet();

        var now = DateTime.Now;
        var isFinished = lessons.Count > 0 && lessons[^1].EndDate <= now;
        var minPercent = course.CertificateMinAttendance ?? 80;

        var dto = new CourseAttendanceDto
        {
            CourseId = course.Id,
            Title = course.Title,
            Instructor = course.Instructor,
            CertificateEnabled = course.CertificateEnabled,
            CertificateMinAttendance = minPercent,
            IsFinished = isFinished,
            Lessons = lessons.Select((l, i) => new AttendanceLessonDto
            {
                Id = l.Id,
                Number = i + 1,
                StartDate = l.StartDate,
                EndDate = l.EndDate,
                Topic = l.Topic
            }).ToList(),
            DefaultLessonId = DefaultLesson(lessons, now)?.Id
        };

        foreach (var r in registrations)
        {
            var own = marks
                .Where(m => m.RegistrationId == r.Id && lessonIds.Contains(m.SessionId))
                .ToDictionary(m => m.SessionId, m => m.Attended);
            var attended = own.Count(m => m.Value);
            var percent = lessons.Count == 0 ? 0 : (int)Math.Round(attended * 100.0 / lessons.Count);

            dto.Participants.Add(new ParticipantAttendanceDto
            {
                RegistrationId = r.Id,
                FullName = r.FullName,
                Email = r.Email,
                Phone = r.Phone,
                Marks = own,
                AttendedCount = attended,
                Percent = percent,
                Eligible = course.CertificateEnabled && isFinished && percent >= minPercent
            });
        }

        return dto;
    }

    public async Task<OperationResultDto> SetAsync(int courseId, int registrationId, int sessionId, bool? attended)
    {
        var course = await _workshops.GetByIdAsync(courseId);

        if (course is null || course.Kind != WorkshopKind.Course)
        {
            return OperationResultDto.Fail("Kurs bulunamadı.");
        }

        if (course.Sessions.All(s => s.Id != sessionId))
        {
            return OperationResultDto.Fail("Ders bulunamadı.");
        }

        var registration = await _workshops.GetRegistrationAsync(courseId, registrationId);

        if (registration is null || registration.Status != RegistrationStatus.Confirmed)
        {
            return OperationResultDto.Fail("Yoklama yalnızca onaylı kayıtlar için alınır.");
        }

        await _workshops.SetSessionAttendanceAsync(sessionId, registrationId, attended);
        return OperationResultDto.Ok();
    }

    public async Task<(IReadOnlyList<CertificateDto> Certificates, string? Error)> GetCertificatesAsync(int courseId, int? registrationId = null)
    {
        var attendance = await GetAsync(courseId);

        if (attendance is null)
        {
            return (Array.Empty<CertificateDto>(), "Kurs bulunamadı.");
        }

        if (!attendance.CertificateEnabled)
        {
            return (Array.Empty<CertificateDto>(), "Bu kursta sertifika kapalı. Kursu düzenleyip “Katılım sertifikası verilsin”i işaretle.");
        }

        if (!attendance.IsFinished)
        {
            return (Array.Empty<CertificateDto>(), "Sertifikalar kurs bitince (son ders tamamlanınca) hazırlanır.");
        }

        var course = (await _workshops.GetByIdAsync(courseId))!;
        var lessons = course.Sessions.OrderBy(s => s.StartDate).ToList();
        var hours = Math.Round(lessons.Sum(l => (l.EndDate - l.StartDate).TotalHours), 1);
        var range = DateRange(lessons[0].StartDate, lessons[^1].EndDate);
        var registrations = await _workshops.GetRegistrationsAsync(courseId);

        var people = attendance.Participants
            .Where(p => p.Eligible && (registrationId is null || p.RegistrationId == registrationId))
            .ToList();

        if (people.Count == 0)
        {
            return (Array.Empty<CertificateDto>(), registrationId is null
                ? $"Devam şartını (%{attendance.CertificateMinAttendance}) sağlayan katılımcı yok."
                : $"Bu katılımcı devam şartını (%{attendance.CertificateMinAttendance}) sağlamıyor.");
        }

        var certificates = people.Select(p =>
        {
            var createdAt = registrations.First(r => r.Id == p.RegistrationId).CreatedAt;

            return new CertificateDto
            {
                RegistrationId = p.RegistrationId,
                FullName = p.FullName,
                CourseTitle = course.Title,
                DateRange = range,
                Hours = hours,
                LessonCount = lessons.Count,
                AttendedCount = p.AttendedCount,
                Instructor = course.Instructor,
                Code = Code(course.Id, p.RegistrationId, createdAt),
                IssuedAt = lessons[^1].EndDate.Date
            };
        }).ToList();

        return (certificates, null);
    }

    /// <summary>Bugün olan ders; yoksa en son başlamış; yoksa ilk ders.</summary>
    private static WorkshopSession? DefaultLesson(List<WorkshopSession> lessons, DateTime now)
    {
        return lessons.FirstOrDefault(l => l.StartDate.Date == now.Date)
               ?? lessons.LastOrDefault(l => l.StartDate <= now)
               ?? lessons.FirstOrDefault();
    }

    private static string DateRange(DateTime start, DateTime end)
    {
        if (start.Date == end.Date)
        {
            return start.ToString("d MMMM yyyy", Turkish);
        }

        return start.Year == end.Year
            ? $"{start.ToString("d MMMM", Turkish)} – {end.ToString("d MMMM yyyy", Turkish)}"
            : $"{start.ToString("d MMMM yyyy", Turkish)} – {end.ToString("d MMMM yyyy", Turkish)}";
    }

    /// <summary>Kısa, tahmin edilmesi zor sertifika numarası.</summary>
    private static string Code(int courseId, int registrationId, DateTime createdAt)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{courseId}:{registrationId}:{createdAt.Ticks}"));
        return $"KF-{courseId:D3}-{registrationId:D4}-{Convert.ToHexString(hash, 0, 2)}";
    }
}
