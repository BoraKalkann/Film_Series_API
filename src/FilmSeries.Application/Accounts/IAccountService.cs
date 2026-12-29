namespace FilmSeries.Application.Accounts;

public interface IAccountService
{
    /// <returns>Kullanıcı yoksa ya da parola yanlışsa null.</returns>
    Task<SignedIn?> LoginAsync(LoginDto dto, CancellationToken cancellationToken);
    Task<RegisterResult> RegisterAsync(RegisterDto dto, CancellationToken cancellationToken);
    /// <returns>Refresh token geçersizse null.</returns>
    Task<SignedIn?> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
}

/// <summary>RefreshToken cevap gövdesine yazılmaz, yalnız HttpOnly cookie olarak gider.</summary>
public record SignedIn(AccountDto Account, string RefreshToken, DateTime SessionExpiresOn);

/// <summary>Başarılıysa SignedIn dolu, değilse Errors dolu.</summary>
public record RegisterResult(SignedIn? SignedIn, IReadOnlyDictionary<string, string[]> Errors);
