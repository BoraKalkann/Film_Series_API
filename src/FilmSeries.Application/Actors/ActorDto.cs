using FilmSeries.Application.Comments;

namespace FilmSeries.Application.Actors;

public class ActorDto
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Biography { get; set; }
    public DateTime? BirthDate { get; set; }
    public required List<CommentDto> Comments { get; set; }
}
