using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

public class SuggestionCreateDto
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public SuggestionTopic Topic { get; set; }
    public string Message { get; set; } = "";
}

public class SuggestionDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Email { get; set; }
    public SuggestionTopic Topic { get; set; }
    public string Message { get; set; } = "";
    public SuggestionStatus Status { get; set; }
    public string? AdminNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class SuggestionUpdateDto
{
    public SuggestionStatus Status { get; set; }
    public string? AdminNote { get; set; }
}
