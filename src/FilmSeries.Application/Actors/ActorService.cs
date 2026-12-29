using FilmSeries.Application.Abstractions;

namespace FilmSeries.Application.Actors;

public class ActorService(IActorRepository actors, IUnitOfWork unitOfWork)
{
    public async Task<List<ActorDto>> ListAsync(CancellationToken cancellationToken)
    {
        var list = await actors.ListAsync(cancellationToken);
        return list.Select(a => a.ToDto()).ToList();
    }

    public async Task<ActorDto?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var actor = await actors.FindAsync(id, cancellationToken);
        return actor?.ToDto();
    }

    public async Task<ActorDto> CreateAsync(CreateActorDto dto, CancellationToken cancellationToken)
    {
        var actor = dto.ToEntity();
        actors.Add(actor);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return actor.ToDto();
    }

    /// <returns>Oyuncu yoksa null.</returns>
    public async Task<ActorDto?> UpdateAsync(int id, UpdateActorDto dto, CancellationToken cancellationToken)
    {
        var actor = await actors.FindAsync(id, cancellationToken);
        if (actor is null)
            return null;

        actor.Name = dto.Name;
        actor.Biography = dto.Biography;
        actor.BirthDate = dto.BirthDate;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return actor.ToDto();
    }

    /// <returns>Oyuncu yoksa false.</returns>
    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var actor = await actors.FindAsync(id, cancellationToken);
        if (actor is null)
            return false;

        actors.Remove(actor);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
