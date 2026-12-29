namespace FilmSeries.Domain;

public class Actor
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string Biography { get; set; } = string.Empty;
    public DateTime? BirthDate { get; set; }
    public string PhotoUrl { get; set; } = string.Empty;

    public List<Comment> Comments { get; set; } = [];
}
