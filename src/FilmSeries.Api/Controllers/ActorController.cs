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
    public async Task<ActionResult<List<ActorDto>>> GetAll(CancellationToken cancellationToken) =>
        await actors.ListAsync(cancellationToken);

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ActorDto>> GetById(int id, CancellationToken cancellationToken) =>
        await actors.GetAsync(id, cancellationToken) is { } actor ? actor : NotFound();

    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    public async Task<ActionResult<ActorDto>> Create(CreateActorDto dto, CancellationToken cancellationToken)
    {
        var actor = await actors.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = actor.Id }, actor);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ActorDto>> Update(int id, UpdateActorDto dto, CancellationToken cancellationToken) =>
        await actors.UpdateAsync(id, dto, cancellationToken) is { } actor ? actor : NotFound();

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        await actors.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
