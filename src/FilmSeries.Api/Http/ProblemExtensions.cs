using FilmSeries.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace FilmSeries.Api.Http;

public static class ProblemExtensions
{
    /// <summary>Servisin başarısız sonucunu HTTP cevabına çevirir.</summary>
    public static ActionResult ToProblem(this ControllerBase controller, Outcome outcome) => outcome switch
    {
        Outcome.NotFound => controller.NotFound(),
        Outcome.Forbidden => controller.Forbid(),
        Outcome.VersionMismatch => controller.Problem(statusCode: StatusCodes.Status412PreconditionFailed, title: "The record has changed, read it again"),
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null)
    };

    /// <summary>Filter'lar için: controller dışında ProblemDetails cevabı.</summary>
    public static IActionResult Problem(this HttpContext context, int statusCode, string title)
    {
        var factory = context.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        return new ObjectResult(factory.CreateProblemDetails(context, statusCode, title)) { StatusCode = statusCode };
    }
}
