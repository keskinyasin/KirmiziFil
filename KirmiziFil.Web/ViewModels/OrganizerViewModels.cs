using KirmiziFil.Dto;

namespace KirmiziFil.Web.ViewModels;

public class OrganizerPageViewModel
{
    public string Token { get; set; } = "";
    public OrganizerSessionDto Session { get; set; } = new();
    public string CommitmentTitle { get; set; } = "";
    public string CommitmentText { get; set; } = "";
    public OrganizerMessageDto Message { get; set; } = new();

    public string BaseUrl => "/duzenleyen/" + Token;
    public RegistrationListDto List => Session.List;
}

public class OrganizerInvalidViewModel
{
    public OrganizerOpenStatus Status { get; set; }
}
