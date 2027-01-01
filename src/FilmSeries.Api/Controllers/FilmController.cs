using FilmSeries.Api.Http;
using FilmSeries.Application;
using FilmSeries.Application.Films;
using FilmSeries.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FilmSeries.Api.Controllers;

[Route("api/films")]
[ApiController]
public class FilmController(FilmService films) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<PageDto<FilmDto>>> GetAll([FromQuery] PageQuery query, CancellationToken cancellationToken)
    {
        var page = await films.ListAsync(query, cancellationToken);
        page.AddPageLinks(Url, nameof(GetAll));
        if (User.IsInRole(Roles.Admin))
            page.Links["create"] = Url.LinkTo(nameof(Create));
        foreach (var film in page.Embedded.Items)
            AddLinks(film);

        return page;
    }

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<FilmDto>> GetById(int id, CancellationToken cancellationToken) =>
        await films.GetAsync(id, cancellationToken) is { } film ? AddLinks(film) : NotFound();

    [Authorize(Roles = Roles.Admin)]
    [Idempotent]
    [HttpPost]
    public async Task<ActionResult<FilmDto>> Create(CreateFilmDto dto, CancellationToken cancellationToken)
    {
        var film = await films.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = film.Id }, AddLinks(film));
    }

    [Authorize(Roles = Roles.Admin)]
    [RequiresIfMatch]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<FilmDto>> Update(int id, UpdateFilmDto dto, CancellationToken cancellationToken)
    {
        var result = await films.UpdateAsync(id, dto, Request.IfMatchVersion(), cancellationToken);
        return result.Outcome == Outcome.Ok ? AddLinks(result.Value!) : this.ToProblem(result.Outcome);
    }

    [Authorize(Roles = Roles.Admin)]
    [RequiresIfMatch]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var outcome = await films.DeleteAsync(id, Request.IfMatchVersion(), cancellationToken);
        return outcome == Outcome.Ok ? NoContent() : this.ToProblem(outcome);
    }

    private FilmDto AddLinks(FilmDto film)
    {
        film.Links["self"] = Url.LinkTo(nameof(GetById), new { id = film.Id });

        if (User.IsInRole(Roles.Admin))
        {
            film.Links["update"] = Url.LinkTo(nameof(Update), new { id = film.Id });
            film.Links["delete"] = Url.LinkTo(nameof(Delete), new { id = film.Id });
        }
        return film;
    }
}
