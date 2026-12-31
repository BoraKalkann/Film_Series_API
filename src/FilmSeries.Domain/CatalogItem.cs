namespace FilmSeries.Domain;

/// <summary>Film ve dizinin ortak atası. Yorumlar tek alandan (CatalogItemId) ikisine de bağlanır.</summary>
public abstract class CatalogItem
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public string PosterUrl { get; set; } = string.Empty;
    public string Genre { get; set; } = string.Empty;
    public decimal Rating { get; set; }

    public uint Version { get; set; }

    public List<Comment> Comments { get; set; } = [];
}
