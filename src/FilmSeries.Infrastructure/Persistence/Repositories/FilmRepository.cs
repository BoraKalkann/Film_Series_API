using FilmSeries.Application;
using FilmSeries.Application.Abstractions;
using FilmSeries.Domain;
using Microsoft.EntityFrameworkCore;

namespace FilmSeries.Infrastructure.Persistence.Repositories;

public class FilmRepository(ApplicationDbContext context): IFilmRepository
{
    public Task<List<Film>> ListAsync(PageQuery query, CancellationToken cancellationToken) =>
        context.Films.AsNoTracking().OrderBy(a => a.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize + 1).ToListAsync(cancellationToken);

    public Task<Film?> FindAsync(int id, CancellationToken cancellationToken) => context.Films.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public void Add(Film film) => context.Films.Add(film);

    public void Remove(Film film) => context.Films.Remove(film);
}
