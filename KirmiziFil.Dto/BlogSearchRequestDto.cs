namespace KirmiziFil.Dto;

public class BlogSearchRequestDto
{
    public string? Search { get; set; }
    public string? Category { get; set; }
    public int? Year { get; set; }
    public int? Month { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 9;
}
