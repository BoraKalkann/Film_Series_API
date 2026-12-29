using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FilmSeries.Application;

public class PageQuery
{
    // Üst sınır, (Page - 1) * PageSize çarpımının int'e sığmasını da sağlar
    [Range(1, 1_000_000)]
    public int Page { get; set; } = 1;
    [Range(1, 50)]
    public int PageSize { get; set; } = 20;
}

public record Embedded<T>(IReadOnlyList<T> Items);

public class PageDto<T> : ResourceDto
{
    public int Page { get; }
    public int PageSize { get; }
    [JsonIgnore]
    public bool HasNext { get; }
    [JsonPropertyName("_embedded")]
    public Embedded<T> Embedded { get; }

    /// <param name="rows">Repository sayfa boyundan bir fazla okur; fazla gelen satır "sonraki sayfa var" demektir.</param>
    public PageDto(IReadOnlyList<T> rows, PageQuery query)
    {
        Page = query.Page;
        PageSize = query.PageSize;
        HasNext = rows.Count > query.PageSize;
        Embedded = new Embedded<T>(rows.Take(query.PageSize).ToList());
    }
}
