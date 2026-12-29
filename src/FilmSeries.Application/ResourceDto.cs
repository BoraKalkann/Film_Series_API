using System.Text.Json.Serialization;

namespace FilmSeries.Application;

public record LinkDto(string Href);

/// <summary>Dışarı dönen her kaynağın ortak yanı. Linkleri Api katmanı doldurur; servis adresleri bilmez.</summary>
public abstract class ResourceDto
{
    [JsonPropertyName("_links")]
    [JsonPropertyOrder(1)]
    public Dictionary<string, LinkDto> Links { get; } = [];

    /// <summary>Gövdede değil ETag başlığında döner. Sürümü olmayan kaynakta null.</summary>
    [JsonIgnore]
    public uint? Version { get; set; }
}
