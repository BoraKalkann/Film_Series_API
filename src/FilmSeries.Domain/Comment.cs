namespace FilmSeries.Domain;

/// <summary>Ya bir oyuncuya ya da bir film/diziye bağlıdır; ikisi birden ya da hiçbiri olamaz (veritabanı kısıtı).</summary>
public class Comment
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Content { get; set; }
    /// <summary>Yazan kullanıcının id'si. Kullanıcı kaydı Infrastructure'da durduğu için burada yalnız id var.</summary>
    public required string AuthorId { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

    public int? ActorId { get; set; }
    public Actor? Actor { get; set; }
    public int? CatalogItemId { get; set; }
    public CatalogItem? CatalogItem { get; set; }
}
