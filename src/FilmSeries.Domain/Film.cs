namespace FilmSeries.Domain;

public class Film : CatalogItem
{
    public DateTime? ReleaseDate { get; set; }
    public int Duration { get; set; }
    public string Director { get; set; } = string.Empty;
}
