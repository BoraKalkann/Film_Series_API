using System.Security.Cryptography;
using FilmSeries.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FilmSeries.Infrastructure.Identity;

public record IssuedSession(string UserId, string RefreshToken, DateTime ExpiresOn);

public class SessionStore(ApplicationDbContext context)
{
    // Yenileme süreyi uzatmaz: çalınan bir oturum da en geç bu kadar sonra ölür
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    public async Task<IssuedSession> StartAsync(string userId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        await context.Sessions.Where(s => s.UserId == userId && s.ExpiresOn <= now).ExecuteDeleteAsync(cancellationToken);

        var secret = NewSecret();
        var session = new Session { Id = Guid.NewGuid(), UserId = userId, SecretHash = SHA256.HashData(secret), ExpiresOn = now + Lifetime };
        context.Sessions.Add(session);
        await context.SaveChangesAsync(cancellationToken);
        return new IssuedSession(userId, Format(session.Id, secret), session.ExpiresOn);
    }

    /// <summary>
    /// Token'ı yenisiyle değiştirir. Kontrol ve değişiklik tek UPDATE'te olduğu için aynı token'la gelen
    /// iki istekten yalnız biri kazanır. Kaybeden, kullanılmış token getirmiş sayılır ve oturum kapanır.
    /// </summary>
    public async Task<IssuedSession?> RotateAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (!TryParse(refreshToken, out var id, out var secret))
            return null;

        var oldHash = SHA256.HashData(secret);
        var newSecret = NewSecret();
        var newHash = SHA256.HashData(newSecret);
        var now = DateTime.UtcNow;

        var rotated = await context.Sessions
            .Where(s => s.Id == id && s.SecretHash == oldHash && s.ExpiresOn > now)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.SecretHash, newHash), cancellationToken);
        if (rotated == 0)
        {
            // Süresi dolmuş ya da kullanılmış token. İkincisi çalınma işaretidir: kimin çaldığı bilinemez, oturum herkese kapanır
            await context.Sessions.Where(s => s.Id == id).ExecuteDeleteAsync(cancellationToken);
            return null;
        }

        var session = await context.Sessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        return session is null ? null : new IssuedSession(session.UserId, Format(id, newSecret), session.ExpiresOn);
    }

    public async Task EndAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (TryParse(refreshToken, out var id, out _))
            await context.Sessions.Where(s => s.Id == id).ExecuteDeleteAsync(cancellationToken);
    }

    private static byte[] NewSecret() => RandomNumberGenerator.GetBytes(32);

    private static string Format(Guid id, byte[] secret) => $"{id:N}.{Convert.ToHexString(secret)}";

    private static bool TryParse(string token, out Guid id, out byte[] secret)
    {
        id = default;
        secret = [];
        var parts = token.Split('.');
        if (parts.Length != 2 || parts[1].Length != 64 || !Guid.TryParseExact(parts[0], "N", out id) || !parts[1].All(char.IsAsciiHexDigit))
            return false;
        secret = Convert.FromHexString(parts[1]);
        return true;
    }
}
