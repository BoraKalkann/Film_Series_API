using FilmSeries.Domain;

namespace FilmSeries.Application.Abstractions;

public interface IActorRepository
{
    Task<List<Actor>> ListAsync(CancellationToken cancellationToken);
    Task<Actor?> FindAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
    void Add(Actor actor);
    void Remove(Actor actor);
}
