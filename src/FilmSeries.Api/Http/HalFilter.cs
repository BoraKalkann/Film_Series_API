using FilmSeries.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FilmSeries.Api.Http;

/// <summary>Kaynak dönen her cevaba hal+json türünü, sürümü varsa ETag'i ekler. Bütün controller'larda kendiliğinden çalışır.</summary>
public class HalFilter : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not ObjectResult { Value: ResourceDto resource } result)
            return;

        result.ContentTypes.Add("application/hal+json");
        if (resource.Version is { } version)
            context.HttpContext.Response.Headers.ETag = $"\"{version}\"";
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}
