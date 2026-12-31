using FilmSeries.Domain;

namespace FilmSeries.Application.Abstractions;

public interface IFilmRepository
{
    Task<List<Film>> ListAsync(PageQuery query, CancellationToken cancellationToken);
    Task<Film?> FindAsync(int id, CancellationToken cancellationToken);
    void Add(Film film);
    void Remove(Film film);
}
