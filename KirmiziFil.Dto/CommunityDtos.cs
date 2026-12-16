using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

public class CommunityApplicationCreateDto
{
    public CommunityApplicationType Type { get; set; }
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public IReadOnlyList<string> Areas { get; set; } = Array.Empty<string>();
    public string? Availability { get; set; }
    public string? Plan { get; set; }
    public string? Message { get; set; }
    public bool CommitmentAccepted { get; set; }
}

public class CommunityApplicationDto
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public CommunityApplicationType Type { get; set; }
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Areas { get; set; }
    public string? Availability { get; set; }
    public string? Plan { get; set; }
    public string? Message { get; set; }
    public DateTime? CommitmentAcceptedAt { get; set; }
    public DateTime NoticeAcknowledgedAt { get; set; }
    public CommunityApplicationStatus Status { get; set; }
    public string? AdminNote { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public static class CommunityLabels
{
    public static string Type(CommunityApplicationType type) => type == CommunityApplicationType.Member ? "Destekçi üye" : "Gönüllü";

    public static string Status(CommunityApplicationStatus status) => status switch
    {
        CommunityApplicationStatus.New => "Yeni",
        CommunityApplicationStatus.Contacted => "Görüşüldü",
        CommunityApplicationStatus.Active => "Aramızda",
        CommunityApplicationStatus.Closed => "Kapandı",
        _ => status.ToString()
    };
}
