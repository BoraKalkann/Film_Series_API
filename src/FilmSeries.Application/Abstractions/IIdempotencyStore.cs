namespace FilmSeries.Application.Abstractions;

public record StoredResponse(int StatusCode, string? ContentType, string? Location, string? ETag, string Body);

public enum IdempotencyOutcome { Executed, Replayed, KeyReused }

public interface IIdempotencyStore
{
    /// <summary>
    /// İşi aynı kullanıcı ve anahtar için bir kez yapar. İş ile kaydı tek transaction'dadır: ya ikisi de kalır ya hiçbiri.
    /// Tekrar gelen istek saklanan cevabı alır (Replayed); anahtar başka bir istekte kullanılmışsa KeyReused döner.
    /// </summary>
    /// <param name="action">Saklanacak cevabı döner. Null dönerse iş geri alınır ve anahtar yeniden kullanılabilir.</param>
    Task<(IdempotencyOutcome Outcome, StoredResponse? Response)> RunAsync(
        string userId, string key, byte[] requestHash, Func<Task<StoredResponse?>> action, CancellationToken cancellationToken);
}
