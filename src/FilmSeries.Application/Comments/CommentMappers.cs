using FilmSeries.Domain;

namespace FilmSeries.Application.Comments;

public static class CommentMappers
{
    public static CommentDto ToDto(this Comment comment) => new()
    {
        Id = comment.Id,
        Title = comment.Title,
        Content = comment.Content,
        CreatedOn = comment.CreatedOn,
        ActorId = comment.ActorId,
        CatalogItemId = comment.CatalogItemId
    };

    public static Comment ToEntity(this CreateCommentDto dto, int actorId, string authorId) => new()
    {
        Title = dto.Title,
        Content = dto.Content,
        ActorId = actorId,
        AuthorId = authorId
    };
}
