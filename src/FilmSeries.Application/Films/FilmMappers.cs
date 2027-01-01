using FilmSeries.Domain;

namespace FilmSeries.Application.Films;

public static class FilmMappers
{
    public static FilmDto ToDto(this Film film) => new()
    {
        Id = film.Id,
        Title = film.Title,
        Description = film.Description,
        Genre = film.Genre,
        Rating = film.Rating,
        ReleaseDate = film.ReleaseDate,
        Duration = film.Duration,
        Director = film.Director,
        Version = film.Version
    };

    public static Film ToEntity(this CreateFilmDto dto) => new()
    {
        Title = dto.Title,
        Description = dto.Description,
        Genre = dto.Genre,
        Rating = dto.Rating,
        ReleaseDate = dto.ReleaseDate,
        Duration = dto.Duration,
        Director = dto.Director
    };
}
