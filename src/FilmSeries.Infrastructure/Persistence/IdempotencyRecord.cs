namespace FilmSeries.Infrastructure.Persistence;

/// <summary>Tamamlanmış bir isteğin saklanan cevabı. Cevap alanları yalnız transaction sürerken boştur.</summary>
public class IdempotencyRecord
{
    public required string UserId { get; set; }
    public required string Key { get; set; }
    public required byte[] RequestHash { get; set; }
    public DateTime CreatedOn { get; set; }
    public int? StatusCode { get; set; }
    public string? ContentType { get; set; }
    public string? Location { get; set; }
    public string? ETag { get; set; }
    public string? Body { get; set; }
}
