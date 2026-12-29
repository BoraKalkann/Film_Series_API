using FilmSeries.Application.Abstractions;
using FilmSeries.Domain;
using Microsoft.EntityFrameworkCore;

namespace FilmSeries.Infrastructure.Persistence.Repositories;

public class ActorRepository(ApplicationDbContext context) : IActorRepository
{
    public Task<List<Actor>> ListAsync(CancellationToken cancellationToken) =>
        context.Actors.AsNoTracking().Include(a => a.Comments).OrderBy(a => a.Id).ToListAsync(cancellationToken);

    public Task<Actor?> FindAsync(int id, CancellationToken cancellationToken) =>
        context.Actors.Include(a => a.Comments).FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
        context.Actors.AnyAsync(a => a.Id == id, cancellationToken);

    public void Add(Actor actor) => context.Actors.Add(actor);

    public void Remove(Actor actor) => context.Actors.Remove(actor);
}
