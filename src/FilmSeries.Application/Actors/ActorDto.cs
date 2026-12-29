namespace FilmSeries.Application.Actors;

public class ActorDto : ResourceDto
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Biography { get; set; }
    public DateTime? BirthDate { get; set; }
}
