namespace FilmSeries.Domain;

public class Series : CatalogItem
{
    public int SeasonCount { get; set; }
    public int EpisodeCount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Creator { get; set; } = string.Empty;
}
