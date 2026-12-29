using FilmSeries.Domain;

namespace FilmSeries.Application.Abstractions;

public interface IActorRepository
{
    /// <returns>Sayfa boyundan bir fazla satır; fazlası sonraki sayfanın varlığını gösterir.</returns>
    Task<List<Actor>> ListAsync(PageQuery query, CancellationToken cancellationToken);
    Task<Actor?> FindAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
    void Add(Actor actor);
    void Remove(Actor actor);
}
