namespace FilmSeries.Infrastructure.Identity;

/// <summary>
/// Bir girişin ömrü. Refresh token "{Id}.{gizli}" biçimindedir ve burada yalnız geçerli gizlinin özeti durur.
/// Her yenilemede özet değişir; eski token'ın tekrar gelmesi böylece ayrı kayıt tutmadan anlaşılır.
/// </summary>
public class Session
{
    public Guid Id { get; set; }
    public required string UserId { get; set; }
    public required byte[] SecretHash { get; set; }
    public DateTime ExpiresOn { get; set; }
}
