using FilmSeries.Application;
using FilmSeries.Application.Abstractions;
using FilmSeries.Domain;
using Microsoft.EntityFrameworkCore;

namespace FilmSeries.Infrastructure.Persistence.Repositories;

public class ActorRepository(ApplicationDbContext context) : IActorRepository
{
    public Task<List<Actor>> ListAsync(PageQuery query, CancellationToken cancellationToken) =>
        context.Actors.AsNoTracking().OrderBy(a => a.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize + 1).ToListAsync(cancellationToken);

    public Task<Actor?> FindAsync(int id, CancellationToken cancellationToken) =>
        context.Actors.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
        context.Actors.AnyAsync(a => a.Id == id, cancellationToken);

    public void Add(Actor actor) => context.Actors.Add(actor);

    public void Remove(Actor actor) => context.Actors.Remove(actor);
}
