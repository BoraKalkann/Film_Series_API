using System.Globalization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FilmSeries.Api.Http;

/// <summary>If-Match göndermeyen değişiklik isteğini 428 ile çevirir. Sürüm Request.IfMatchVersion() ile okunur.</summary>
public sealed class RequiresIfMatchAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (string.IsNullOrEmpty(context.HttpContext.Request.Headers.IfMatch))
            context.Result = context.HttpContext.Problem(StatusCodes.Status428PreconditionRequired, "If-Match header is required");
    }
}

public static class IfMatchExtensions
{
    /// <returns>
    /// Bizim verdiğimiz biçimde tek bir ETag değilse null. Null hiçbir sürüme eşit olmadığı için sonuç 412 olur;
    /// "*" da böyledir, çünkü "ne olursa olsun üstüne yaz" demektir.
    /// </returns>
    public static uint? IfMatchVersion(this HttpRequest request)
    {
        var value = request.Headers.IfMatch.ToString();
        return value is ['"', .. var digits, '"'] && uint.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var version)
            ? version
            : null;
    }
}
