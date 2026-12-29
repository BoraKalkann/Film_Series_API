using FilmSeries.Api.Http;
using FilmSeries.Application;
using FilmSeries.Application.Actors;
using FilmSeries.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FilmSeries.Api.Controllers;

[Route("api/actors")]
[ApiController]
public class ActorController(ActorService actors) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<PageDto<ActorDto>>> GetAll([FromQuery] PageQuery query, CancellationToken cancellationToken)
    {
        var page = await actors.ListAsync(query, cancellationToken);
        page.AddPageLinks(Url, nameof(GetAll));
        if (User.IsInRole(Roles.Admin))
            page.Links["create"] = Url.LinkTo(nameof(Create));
        foreach (var actor in page.Embedded.Items)
            AddLinks(actor);
        return page;
    }

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ActorDto>> GetById(int id, CancellationToken cancellationToken) =>
        await actors.GetAsync(id, cancellationToken) is { } actor ? AddLinks(actor) : NotFound();

    [Authorize(Roles = Roles.Admin)]
    [Idempotent]
    [HttpPost]
    public async Task<ActionResult<ActorDto>> Create(CreateActorDto dto, CancellationToken cancellationToken)
    {
        var actor = await actors.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = actor.Id }, AddLinks(actor));
    }

    [Authorize(Roles = Roles.Admin)]
    [RequiresIfMatch]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ActorDto>> Update(int id, UpdateActorDto dto, CancellationToken cancellationToken)
    {
        var result = await actors.UpdateAsync(id, dto, Request.IfMatchVersion(), cancellationToken);
        return result.Outcome == Outcome.Ok ? AddLinks(result.Value!) : this.ToProblem(result.Outcome);
    }

    [Authorize(Roles = Roles.Admin)]
    [RequiresIfMatch]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var outcome = await actors.DeleteAsync(id, Request.IfMatchVersion(), cancellationToken);
        return outcome == Outcome.Ok ? NoContent() : this.ToProblem(outcome);
    }

    // Yalnız kullanıcının yapabileceği işlemin linki döner. Bu bir yetki kontrolü değildir, onu [Authorize] yapar
    private ActorDto AddLinks(ActorDto actor)
    {
        actor.Links["self"] = Url.LinkTo(nameof(GetById), new { id = actor.Id });
        actor.Links["comments"] = Url.LinkTo(nameof(CommentController.GetAll), new { actorId = actor.Id }, "Comment");
        if (User.IsInRole(Roles.Admin))
        {
            actor.Links["update"] = Url.LinkTo(nameof(Update), new { id = actor.Id });
            actor.Links["delete"] = Url.LinkTo(nameof(Delete), new { id = actor.Id });
        }
        return actor;
    }
}
