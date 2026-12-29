using FilmSeries.Application.Abstractions;
using FilmSeries.Domain;
using Microsoft.EntityFrameworkCore;

namespace FilmSeries.Infrastructure.Persistence.Repositories;

public class CommentRepository(ApplicationDbContext context) : ICommentRepository
{
    public Task<List<Comment>> ListAsync(CancellationToken cancellationToken) =>
        context.Comments.AsNoTracking().OrderBy(c => c.Id).ToListAsync(cancellationToken);

    public Task<Comment?> FindAsync(int id, CancellationToken cancellationToken) =>
        context.Comments.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public void Add(Comment comment) => context.Comments.Add(comment);

    public void Remove(Comment comment) => context.Comments.Remove(comment);
}
