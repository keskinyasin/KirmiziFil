namespace KirmiziFil.Dto;

/// <summary>Başarılı/başarısız sonucu ve kullanıcıya gösterilecek hata mesajlarını taşır.</summary>
public class OperationResultDto
{
    public bool Succeeded { get; init; }

    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    /// <summary>Yeni oluşturulan kaydın kimliği (varsa).</summary>
    public int? Id { get; init; }

    /// <summary>Başarılı işlemde kullanıcıya gösterilecek ek bilgi (örn. "2 kişi bekleme listesinden alındı").</summary>
    public string? Message { get; init; }

    public static OperationResultDto Ok(string? message) => new() { Succeeded = true, Message = message };

    public static OperationResultDto Ok() => new() { Succeeded = true };

    public static OperationResultDto Ok(int id) => new() { Succeeded = true, Id = id };

    public static OperationResultDto Fail(params string[] errors) => new() { Succeeded = false, Errors = errors };

    public static OperationResultDto Fail(IEnumerable<string> errors) => new() { Succeeded = false, Errors = errors.ToList() };
}
