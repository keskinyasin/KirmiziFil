namespace KirmiziFil.Dto;

/// <summary>Başarılı/başarısız sonucu ve kullanıcıya gösterilecek hata mesajlarını taşır.</summary>
public class OperationResultDto
{
    public bool Succeeded { get; init; }

    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public static OperationResultDto Ok() => new() { Succeeded = true };

    public static OperationResultDto Fail(params string[] errors) => new() { Succeeded = false, Errors = errors };

    public static OperationResultDto Fail(IEnumerable<string> errors) => new() { Succeeded = false, Errors = errors.ToList() };
}
