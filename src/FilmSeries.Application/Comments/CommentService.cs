using FilmSeries.Application.Abstractions;

namespace FilmSeries.Application.Comments;

public class CommentService(ICommentRepository comments, IActorRepository actors, IUnitOfWork unitOfWork)
{
    public async Task<List<CommentDto>> ListAsync(CancellationToken cancellationToken)
    {
        var list = await comments.ListAsync(cancellationToken);
        return list.Select(c => c.ToDto()).ToList();
    }

    public async Task<CommentDto?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var comment = await comments.FindAsync(id, cancellationToken);
        return comment?.ToDto();
    }

    /// <returns>Oyuncu yoksa null.</returns>
    public async Task<CommentDto?> CreateForActorAsync(int actorId, CreateCommentDto dto, CancellationToken cancellationToken)
    {
        if (!await actors.ExistsAsync(actorId, cancellationToken))
            return null;

        var comment = dto.ToEntity(actorId);
        comments.Add(comment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return comment.ToDto();
    }

    /// <returns>Yorum yoksa null.</returns>
    public async Task<CommentDto?> UpdateAsync(int id, UpdateCommentDto dto, CancellationToken cancellationToken)
    {
        var comment = await comments.FindAsync(id, cancellationToken);
        if (comment is null)
            return null;

        comment.Title = dto.Title;
        comment.Content = dto.Content;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return comment.ToDto();
    }

    /// <returns>Silinen yorum; yoksa null.</returns>
    public async Task<CommentDto?> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var comment = await comments.FindAsync(id, cancellationToken);
        if (comment is null)
            return null;

        comments.Remove(comment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return comment.ToDto();
    }
}
