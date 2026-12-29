using FilmSeries.Domain;

namespace FilmSeries.Application.Abstractions;

public interface ICommentRepository
{
    Task<List<Comment>> ListAsync(CancellationToken cancellationToken);
    Task<Comment?> FindAsync(int id, CancellationToken cancellationToken);
    void Add(Comment comment);
    void Remove(Comment comment);
}
