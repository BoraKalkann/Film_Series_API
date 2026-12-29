namespace FilmSeries.Application.Comments;

public class CommentDto
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Content { get; set; }
    public DateTime CreatedOn { get; set; }
    public int? ActorId { get; set; }
    public int? CatalogItemId { get; set; }
}
