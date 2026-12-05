namespace KirmiziFil.Dto;

public enum LoginResult
{
    Success,
    InvalidCredentials,

    /// <summary>Çok sayıda hatalı deneme ya da hesap devre dışı.</summary>
    LockedOut
}
