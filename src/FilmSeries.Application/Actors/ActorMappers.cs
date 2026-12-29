using FilmSeries.Domain;

namespace FilmSeries.Application.Actors;

public static class ActorMappers
{
    public static ActorDto ToDto(this Actor actor) => new()
    {
        Id = actor.Id,
        Name = actor.Name,
        Biography = actor.Biography,
        BirthDate = actor.BirthDate,
        Version = actor.Version
    };

    public static Actor ToEntity(this CreateActorDto dto) => new()
    {
        Name = dto.Name,
        Biography = dto.Biography,
        BirthDate = dto.BirthDate
    };
}
