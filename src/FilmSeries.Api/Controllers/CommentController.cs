using FilmSeries.Api.Http;
using FilmSeries.Api.Security;
using FilmSeries.Application;
using FilmSeries.Application.Comments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FilmSeries.Api.Controllers;

[Route("api/comments")]
[ApiController]
public class CommentController(CommentService comments) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<List<CommentDto>>> GetAll([FromQuery] int? actorId, CancellationToken cancellationToken) =>
        await comments.ListAsync(actorId, cancellationToken);

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CommentDto>> GetById(int id, CancellationToken cancellationToken) =>
        await comments.GetAsync(id, cancellationToken) is { } comment ? comment : NotFound();

    [HttpPost("{actorId:int}")]
    public async Task<ActionResult<CommentDto>> Create(int actorId, CreateCommentDto dto, CancellationToken cancellationToken)
    {
        var comment = await comments.CreateForActorAsync(actorId, dto, User.ToCurrentUser(), cancellationToken);
        return comment is null
            ? Problem(statusCode: StatusCodes.Status400BadRequest, title: "Actor does not exist")
            : CreatedAtAction(nameof(GetById), new { id = comment.Id }, comment);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CommentDto>> Update(int id, UpdateCommentDto dto, CancellationToken cancellationToken) =>
        ToResponse(await comments.UpdateAsync(id, dto, User.ToCurrentUser(), cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<CommentDto>> Delete(int id, CancellationToken cancellationToken) =>
        ToResponse(await comments.DeleteAsync(id, User.ToCurrentUser(), cancellationToken));

    private ActionResult<CommentDto> ToResponse(Result<CommentDto> result) =>
        result.Outcome == Outcome.Ok ? result.Value! : this.ToProblem(result.Outcome);
}
