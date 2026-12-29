using FilmSeries.Application.Comments;
using Microsoft.AspNetCore.Mvc;

namespace FilmSeries.Api.Controllers;

[Route("api/comments")]
[ApiController]
public class CommentController(CommentService comments) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CommentDto>>> GetAll(CancellationToken cancellationToken) =>
        await comments.ListAsync(cancellationToken);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CommentDto>> GetById(int id, CancellationToken cancellationToken) =>
        await comments.GetAsync(id, cancellationToken) is { } comment ? comment : NotFound();

    [HttpPost("{actorId:int}")]
    public async Task<ActionResult<CommentDto>> Create(int actorId, CreateCommentDto dto, CancellationToken cancellationToken)
    {
        var comment = await comments.CreateForActorAsync(actorId, dto, cancellationToken);
        return comment is null
            ? Problem(statusCode: StatusCodes.Status400BadRequest, title: "Actor does not exist")
            : CreatedAtAction(nameof(GetById), new { id = comment.Id }, comment);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CommentDto>> Update(int id, UpdateCommentDto dto, CancellationToken cancellationToken) =>
        await comments.UpdateAsync(id, dto, cancellationToken) is { } comment ? comment : NotFound();

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<CommentDto>> Delete(int id, CancellationToken cancellationToken) =>
        await comments.DeleteAsync(id, cancellationToken) is { } comment ? comment : NotFound();
}
