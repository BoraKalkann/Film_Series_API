namespace FilmSeries.Application.Abstractions;

/// <summary>Repository'ler yalnız değişikliği işaretler; hepsini tek seferde kaydetmek servisin işidir.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <returns>Kayıt, okunduğundan beri başkası tarafından değiştirilmiş ya da silinmişse false; hiçbir şey yazılmaz.</returns>
    Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken);
}
