using FilmSeries.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace FilmSeries.Infrastructure.Persistence;

public class IdempotencyStore(ApplicationDbContext context) : IIdempotencyStore
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    public async Task<(IdempotencyOutcome Outcome, StoredResponse? Response)> RunAsync(
        string userId, string key, byte[] requestHash, Func<Task<StoredResponse?>> action, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var expired = now - Lifetime;
        await context.IdempotencyRecords.Where(r => r.UserId == userId && r.CreatedOn <= expired).ExecuteDeleteAsync(cancellationToken);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // Aynı anahtarla aynı anda gelen ikinci istek burada ilkinin bitmesini bekler:
        // ilki kaydedildiyse 0 satır eklenir, geri alındıysa iş bu isteğe kalır
        var inserted = await context.Database.ExecuteSqlAsync($"""
            INSERT INTO "IdempotencyRecords" ("UserId", "Key", "RequestHash", "CreatedOn")
            VALUES ({userId}, {key}, {requestHash}, {now})
            ON CONFLICT DO NOTHING
            """, cancellationToken);

        var record = context.IdempotencyRecords.Where(r => r.UserId == userId && r.Key == key);
        if (inserted == 0)
        {
            var stored = await record.AsNoTracking().SingleAsync(cancellationToken);
            return stored.RequestHash.AsSpan().SequenceEqual(requestHash)
                ? (IdempotencyOutcome.Replayed, new StoredResponse(stored.StatusCode!.Value, stored.ContentType, stored.Location, stored.ETag, stored.Body!))
                : (IdempotencyOutcome.KeyReused, null);
        }

        // Commit edilmeden çıkılırsa transaction kendiliğinden geri alınır
        var response = await action();
        if (response is not null)
        {
            await record.ExecuteUpdateAsync(set => set
                .SetProperty(r => r.StatusCode, response.StatusCode)
                .SetProperty(r => r.ContentType, response.ContentType)
                .SetProperty(r => r.Location, response.Location)
                .SetProperty(r => r.ETag, response.ETag)
                .SetProperty(r => r.Body, response.Body), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        return (IdempotencyOutcome.Executed, response);
    }
}
