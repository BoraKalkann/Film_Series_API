using FilmSeries.Application.Abstractions;

namespace FilmSeries.Application.Actors;

public class ActorService(IActorRepository actors, IUnitOfWork unitOfWork)
{
    public async Task<PageDto<ActorDto>> ListAsync(PageQuery query, CancellationToken cancellationToken)
    {
        var rows = await actors.ListAsync(query, cancellationToken);
        return new PageDto<ActorDto>(rows.Select(a => a.ToDto()).ToList(), query);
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

    /// <param name="version">İstemcinin en son gördüğü sürüm.</param>
    public async Task<Result<ActorDto>> UpdateAsync(int id, UpdateActorDto dto, uint? version, CancellationToken cancellationToken)
    {
        var actor = await actors.FindAsync(id, cancellationToken);
        if (actor is null)
            return Outcome.NotFound;
        if (actor.Version != version)
            return Outcome.VersionMismatch;

        actor.Name = dto.Name;
        actor.Biography = dto.Biography;
        actor.BirthDate = dto.BirthDate;
        // Yukarıdaki kontrol yetmez: okuma ile kayıt arasında başka bir istek araya girebilir
        return await unitOfWork.TrySaveChangesAsync(cancellationToken) ? actor.ToDto() : Outcome.VersionMismatch;
    }

    /// <param name="version">İstemcinin en son gördüğü sürüm.</param>
    public async Task<Outcome> DeleteAsync(int id, uint? version, CancellationToken cancellationToken)
    {
        var actor = await actors.FindAsync(id, cancellationToken);
        if (actor is null)
            return Outcome.NotFound;
        if (actor.Version != version)
            return Outcome.VersionMismatch;

        actors.Remove(actor);
        return await unitOfWork.TrySaveChangesAsync(cancellationToken) ? Outcome.Ok : Outcome.VersionMismatch;
    }
}
