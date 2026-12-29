namespace FilmSeries.Application.Abstractions;

/// <summary>Repository'ler yalnız değişikliği işaretler; hepsini tek seferde kaydetmek servisin işidir.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
