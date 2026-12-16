using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>Topluluk: gönüllü ve destekçi üye başvuruları.</summary>
public interface ICommunityService
{
    IReadOnlyList<string> VolunteerAreas { get; }
    IReadOnlyList<string> Availabilities { get; }
    IReadOnlyList<string> MemberPlans { get; }

    Task CreateAsync(CommunityApplicationCreateDto dto);

    Task<List<CommunityApplicationDto>> GetAsync(CommunityApplicationType? type, CommunityApplicationStatus? status);

    Task<CommunityApplicationDto?> GetAsync(int id);

    Task<Dictionary<(CommunityApplicationType Type, CommunityApplicationStatus Status), int>> CountAsync();

    Task<int> CountNewAsync();

    Task<OperationResultDto> UpdateAsync(int id, CommunityApplicationStatus status, string? note);

    Task<OperationResultDto> DeleteAsync(int id);
}

public class CommunityService : ICommunityService
{
    private static readonly string[] Areas =
        ["Tamir", "Vegan Food / kafe", "Atölye ve kurs", "İkinci el", "Etkinlik düzeni", "İletişim ve tasarım", "Çocuk etkinlikleri", "Her konuda yardım"];

    private static readonly string[] Times = ["Hafta içi gündüz", "Hafta içi akşam", "Hafta sonu", "Etkinlik etkinlik"];

    private static readonly string[] Plans = ["Aylık", "Yıllık", "Tek seferlik destek"];

    private readonly ICommunityRepository _repository;
    private readonly INotificationCenter _center;

    public CommunityService(ICommunityRepository repository, INotificationCenter center)
    {
        _repository = repository;
        _center = center;
    }

    public IReadOnlyList<string> VolunteerAreas => Areas;
    public IReadOnlyList<string> Availabilities => Times;
    public IReadOnlyList<string> MemberPlans => Plans;

    public async Task CreateAsync(CommunityApplicationCreateDto dto)
    {
        var isVolunteer = dto.Type == CommunityApplicationType.Volunteer;
        var areas = dto.Areas.Where(a => Areas.Contains(a)).Distinct().ToList();

        var application = new CommunityApplication
        {
            Type = dto.Type,
            FullName = Clip(dto.FullName, 100) ?? "",
            Phone = Clip(dto.Phone, 20),
            Email = Clip(dto.Email, 150),
            Areas = isVolunteer && areas.Count > 0 ? string.Join(", ", areas) : null,
            Availability = isVolunteer && Times.Contains(dto.Availability) ? dto.Availability : null,
            Plan = !isVolunteer && Plans.Contains(dto.Plan) ? dto.Plan : null,
            Message = Clip(dto.Message, 1500),
            CommitmentAcceptedAt = isVolunteer && dto.CommitmentAccepted ? DateTime.Now : null,
            NoticeAcknowledgedAt = DateTime.Now
        };

        _repository.Add(application);
        await _repository.SaveAsync();

        await _center.NotifyAsync(NotificationRequests.NewCommunityApplication(
            application.Id, application.FullName, CommunityLabels.Type(application.Type), application.Areas ?? application.Plan));
    }

    public async Task<List<CommunityApplicationDto>> GetAsync(CommunityApplicationType? type, CommunityApplicationStatus? status)
    {
        return (await _repository.GetAsync(type, status)).Select(ToDto).ToList();
    }

    public async Task<CommunityApplicationDto?> GetAsync(int id)
    {
        var application = await _repository.GetAsync(id);
        return application is null ? null : ToDto(application);
    }

    public Task<Dictionary<(CommunityApplicationType Type, CommunityApplicationStatus Status), int>> CountAsync() => _repository.CountAsync();

    public async Task<int> CountNewAsync()
    {
        var counts = await _repository.CountAsync();
        return counts.Where(c => c.Key.Status == CommunityApplicationStatus.New).Sum(c => c.Value);
    }

    public async Task<OperationResultDto> UpdateAsync(int id, CommunityApplicationStatus status, string? note)
    {
        var application = await _repository.GetAsync(id);

        if (application is null)
        {
            return OperationResultDto.Fail("Başvuru bulunamadı.");
        }

        application.Status = Enum.IsDefined(status) ? status : application.Status;
        application.AdminNote = Clip(note, 1000);
        application.UpdatedAt = DateTime.Now;
        await _repository.SaveAsync();

        return OperationResultDto.Ok("Başvuru güncellendi.");
    }

    public async Task<OperationResultDto> DeleteAsync(int id)
    {
        var application = await _repository.GetAsync(id);

        if (application is null)
        {
            return OperationResultDto.Fail("Başvuru bulunamadı.");
        }

        _repository.Remove(application);
        await _repository.SaveAsync();
        return OperationResultDto.Ok("Başvuru ve kişisel bilgileri silindi.");
    }

    private static CommunityApplicationDto ToDto(CommunityApplication a) => new()
    {
        Id = a.Id,
        CreatedAt = a.CreatedAt,
        Type = a.Type,
        FullName = a.FullName,
        Phone = a.Phone,
        Email = a.Email,
        Areas = a.Areas,
        Availability = a.Availability,
        Plan = a.Plan,
        Message = a.Message,
        CommitmentAcceptedAt = a.CommitmentAcceptedAt,
        NoticeAcknowledgedAt = a.NoticeAcknowledgedAt,
        Status = a.Status,
        AdminNote = a.AdminNote,
        UpdatedAt = a.UpdatedAt
    };

    private static string? Clip(string? value, int max)
    {
        var text = (value ?? "").Trim();
        return text.Length == 0 ? null : text.Length > max ? text[..max] : text;
    }
}
