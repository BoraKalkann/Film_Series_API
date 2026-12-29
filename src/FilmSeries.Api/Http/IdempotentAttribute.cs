using System.Security.Cryptography;
using System.Text;
using FilmSeries.Api.Security;
using FilmSeries.Application.Abstractions;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FilmSeries.Api.Http;

/// <summary>
/// Kayıt oluşturan POST'u tekrar gönderilebilir yapar: aynı Idempotency-Key ile gelen ikinci istek yeni kayıt açmaz,
/// ilkinin cevabını alır. Giriş isteyen uçlarda kullanılır.
/// </summary>
public sealed class IdempotentAttribute() : TypeFilterAttribute(typeof(IdempotencyFilter))
{
    public const string Header = "Idempotency-Key";
}

public class IdempotencyFilter(IIdempotencyStore store) : IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var http = context.HttpContext;
        var key = http.Request.Headers[IdempotentAttribute.Header].ToString();
        if (key.Length is 0 or > 100)
        {
            context.Result = http.Problem(StatusCodes.Status400BadRequest, $"{IdempotentAttribute.Header} header is required, at most 100 characters");
            return;
        }

        var hash = await HashAsync(http.Request, http.RequestAborted);

        // Cevap önce belleğe yazılır: istemci "oldu" cevabını ancak transaction kaydedildikten sonra görmeli
        var realBody = http.Response.Body;
        using var buffer = new MemoryStream();
        http.Response.Body = buffer;
        (IdempotencyOutcome Outcome, StoredResponse? Response) result;
        try
        {
            result = await store.RunAsync(http.User.ToCurrentUser().Id, key, hash, async () =>
            {
                var executed = await next();
                var succeeded = executed.Exception is null && http.Response.StatusCode is >= 200 and < 300;
                return succeeded ? Capture(http.Response, buffer) : null;
            }, http.RequestAborted);
        }
        finally
        {
            http.Response.Body = realBody;
        }

        switch (result.Outcome)
        {
            case IdempotencyOutcome.Executed:
                buffer.Position = 0;
                await buffer.CopyToAsync(realBody, http.RequestAborted);
                break;
            case IdempotencyOutcome.Replayed:
                context.Result = Replay(http.Response, result.Response!);
                break;
            case IdempotencyOutcome.KeyReused:
                context.Result = http.Problem(StatusCodes.Status422UnprocessableEntity, $"{IdempotentAttribute.Header} was already used for a different request");
                break;
        }
    }

    // Adres de özete girer: aynı anahtar başka bir uçta kullanılırsa oradaki cevap dönmemeli
    private static async Task<byte[]> HashAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        request.EnableBuffering();
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Encoding.UTF8.GetBytes($"{request.Method} {request.GetEncodedPathAndQuery()}\n"));
        var chunk = new byte[4096];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
            hash.AppendData(chunk, 0, read);
        request.Body.Position = 0;
        return hash.GetHashAndReset();
    }

    private static StoredResponse Capture(HttpResponse response, MemoryStream body) => new(
        response.StatusCode, response.ContentType, response.Headers.Location, response.Headers.ETag, Encoding.UTF8.GetString(body.ToArray()));

    private static ContentResult Replay(HttpResponse response, StoredResponse stored)
    {
        response.Headers.Location = stored.Location;
        response.Headers.ETag = stored.ETag;
        response.Headers["Idempotent-Replayed"] = "true";
        return new ContentResult { StatusCode = stored.StatusCode, ContentType = stored.ContentType, Content = stored.Body };
    }
}
