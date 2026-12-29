using FilmSeries.Application.Actors;
using Microsoft.AspNetCore.Mvc;

namespace FilmSeries.Api.Controllers;

[Route("api/actors")]
[ApiController]
public class ActorController(ActorService actors) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ActorDto>>> GetAll(CancellationToken cancellationToken) =>
        await actors.ListAsync(cancellationToken);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ActorDto>> GetById(int id, CancellationToken cancellationToken) =>
        await actors.GetAsync(id, cancellationToken) is { } actor ? actor : NotFound();

    [HttpPost]
    public async Task<ActionResult<ActorDto>> Create(CreateActorDto dto, CancellationToken cancellationToken)
    {
        var actor = await actors.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = actor.Id }, actor);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ActorDto>> Update(int id, UpdateActorDto dto, CancellationToken cancellationToken) =>
        await actors.UpdateAsync(id, dto, cancellationToken) is { } actor ? actor : NotFound();

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        await actors.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
