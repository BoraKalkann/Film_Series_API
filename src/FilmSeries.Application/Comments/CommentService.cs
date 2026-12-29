using FilmSeries.Application.Abstractions;

namespace FilmSeries.Application.Comments;

public class CommentService(ICommentRepository comments, IActorRepository actors, IUnitOfWork unitOfWork)
{
    public async Task<List<CommentDto>> ListAsync(int? actorId, CancellationToken cancellationToken)
    {
        var list = await comments.ListAsync(actorId, cancellationToken);
        return list.Select(c => c.ToDto()).ToList();
    }

    public async Task<CommentDto?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var comment = await comments.FindAsync(id, cancellationToken);
        return comment?.ToDto();
    }

    /// <returns>Oyuncu yoksa null.</returns>
    public async Task<CommentDto?> CreateForActorAsync(int actorId, CreateCommentDto dto, CurrentUser user, CancellationToken cancellationToken)
    {
        if (!await actors.ExistsAsync(actorId, cancellationToken))
            return null;

        var comment = dto.ToEntity(actorId, user.Id);
        comments.Add(comment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return comment.ToDto();
    }

    /// <summary>Yorumu yalnız yazarı düzenler; admin başkasının ağzından yazamaz.</summary>
    public async Task<Result<CommentDto>> UpdateAsync(int id, UpdateCommentDto dto, CurrentUser user, CancellationToken cancellationToken)
    {
        var comment = await comments.FindAsync(id, cancellationToken);
        if (comment is null)
            return Outcome.NotFound;
        if (comment.AuthorId != user.Id)
            return Outcome.Forbidden;

        comment.Title = dto.Title;
        comment.Content = dto.Content;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return comment.ToDto();
    }

    /// <summary>Yorumu yazarı ya da admin siler. Silinen yorumu döner.</summary>
    public async Task<Result<CommentDto>> DeleteAsync(int id, CurrentUser user, CancellationToken cancellationToken)
    {
        var comment = await comments.FindAsync(id, cancellationToken);
        if (comment is null)
            return Outcome.NotFound;
        if (comment.AuthorId != user.Id && !user.IsAdmin)
            return Outcome.Forbidden;

        comments.Remove(comment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return comment.ToDto();
    }
}
