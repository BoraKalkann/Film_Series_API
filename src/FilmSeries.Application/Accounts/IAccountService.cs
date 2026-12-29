namespace FilmSeries.Application.Accounts;

public interface IAccountService
{
    /// <returns>Kullanıcı yoksa ya da parola yanlışsa null.</returns>
    Task<AccountDto?> LoginAsync(LoginDto dto);
    Task<RegisterResult> RegisterAsync(RegisterDto dto);
}

/// <summary>Başarılıysa Account dolu, değilse Errors dolu.</summary>
public record RegisterResult(AccountDto? Account, IReadOnlyDictionary<string, string[]> Errors);
