using FilmSeries.Application.Abstractions;

namespace FilmSeries.Application.Films;

public class FilmService(IFilmRepository films, IUnitOfWork unitOfWork)
{
    public async Task<PageDto<FilmDto>> ListAsync(PageQuery query, CancellationToken cancellationToken)
    {
        var rows = await films.ListAsync(query, cancellationToken);
        return new PageDto<FilmDto>(rows.Select(f => f.ToDto()).ToList(), query);
    }

    public async Task<FilmDto?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var film = await films.FindAsync(id, cancellationToken);
        return film?.ToDto();
    }

    public async Task<FilmDto> CreateAsync(CreateFilmDto dto, CancellationToken cancellationToken)
    {
        var film = dto.ToEntity();
        films.Add(film);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return film.ToDto();
    }

    public async Task<Result<FilmDto>> UpdateAsync(int id, UpdateFilmDto dto, uint? version, CancellationToken cancellationToken)
    {
        var film = await films.FindAsync(id, cancellationToken);
        if (film is null)
            return Outcome.NotFound;
        if (film.Version != version)
            return Outcome.VersionMismatch;

        film.Title = dto.Title;
        film.Description = dto.Description;
        film.Genre = dto.Genre;
        film.Rating = dto.Rating;
        film.ReleaseDate = dto.ReleaseDate;
        film.Duration = dto.Duration;
        film.Director = dto.Director;

        return await unitOfWork.TrySaveChangesAsync(cancellationToken) ? film.ToDto() : Outcome.VersionMismatch;
    }

    public async Task<Outcome> DeleteAsync(int id, uint? version, CancellationToken cancellationToken)
    {
        var film = await films.FindAsync(id, cancellationToken);
        if (film is null)
            return Outcome.NotFound;
        if (film.Version != version)
            return Outcome.VersionMismatch;

        films.Remove(film);
        return await unitOfWork.TrySaveChangesAsync(cancellationToken) ? Outcome.Ok : Outcome.VersionMismatch;
    }
}
