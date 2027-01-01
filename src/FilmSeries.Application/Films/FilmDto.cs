namespace FilmSeries.Application.Films;

public class FilmDto : ResourceDto
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public string Genre { get; set; } = string.Empty;
    public decimal Rating { get; set; }
    public DateTime? ReleaseDate { get; set; }
    public int Duration { get; set; }
    public string Director { get; set; } = string.Empty;
}
