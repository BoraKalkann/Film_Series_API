using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FilmSeries.Tests;

[Collection(ApiCollection.Name)]
public class AuthorizationTests(ApiFactory factory)
{
    private static readonly object Actor = new { name = "Oyuncu", biography = "Biyografi" };
    private static readonly object Film = new { title = "Film", description = "Açıklama", genre = "Dram", rating = 8.5, duration = 120, director = "Yönetmen" };
    private static readonly object Comment = new { title = "Yeni başlık", content = "Yeni içerik" };

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    // Yeni bir uç açıksa bu liste elle güncellenmeli; kazara açılan uç burada yakalanır
    [Fact]
    public void Girissiz_acik_uclar_yalniz_bunlar()
    {
        var open = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => $"{e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods[0] ?? "*"} /{e.RoutePattern.RawText!.TrimStart('/')}")
            .Order(StringComparer.Ordinal);

        Assert.Equal(
        [
            "* /health",
            "GET /api",
            "GET /api/actors",
            "GET /api/actors/{id:int}",
            "GET /api/comments",
            "GET /api/comments/{id:int}",
            "GET /api/films",
            "GET /api/films/{id:int}",
            "POST /api/account/login",
            "POST /api/account/logout",
            "POST /api/account/refresh",
            "POST /api/account/register"
        ], open);
    }

    [Fact]
    public async Task Oyuncuyu_yalniz_admin_degistirir()
    {
        var id = await factory.AdminClient.CreateActorAsync();

        foreach (var (client, expected) in new[]
        {
            (factory.CreateClient(), HttpStatusCode.Unauthorized),
            (await factory.CreateUserClientAsync(), HttpStatusCode.Forbidden)
        })
        {
            Assert.Equal(expected, (await client.PostAsJsonAsync("/api/actors", Actor, _ct)).StatusCode);
            Assert.Equal(expected, (await client.PutAsJsonAsync($"/api/actors/{id}", Actor, _ct)).StatusCode);
            Assert.Equal(expected, (await client.DeleteAsync($"/api/actors/{id}", _ct)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/actors/{id}", _ct)).StatusCode);
        }
    }

    [Fact]
    public async Task Filmi_yalniz_admin_degistirir()
    {
        var id = await factory.AdminClient.CreateFilmAsync();

        foreach (var (client, expected) in new[]
        {
            (factory.CreateClient(), HttpStatusCode.Unauthorized),
            (await factory.CreateUserClientAsync(), HttpStatusCode.Forbidden)
        })
        {
            Assert.Equal(expected, (await client.PostAsJsonAsync("/api/films", Film, _ct)).StatusCode);
            Assert.Equal(expected, (await client.PutAsJsonAsync($"/api/films/{id}", Film, _ct)).StatusCode);
            Assert.Equal(expected, (await client.DeleteAsync($"/api/films/{id}", _ct)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/films/{id}", _ct)).StatusCode);
        }
    }

    [Fact]
    public async Task Yorumu_yazari_duzenler_yazari_ya_da_admin_siler()
    {
        var actorId = await factory.AdminClient.CreateActorAsync();
        var author = await factory.CreateUserClientAsync();
        var stranger = await factory.CreateUserClientAsync();
        var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync($"/api/comments/{actorId}", Comment, _ct)).StatusCode);
        var url = (await author.PostAsJsonAsync($"/api/comments/{actorId}", Comment, _ct)).Headers.Location;

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.DeleteAsync(url, _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.PutAsJsonAsync(url, Comment, _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.DeleteAsync(url, _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await factory.AdminClient.PutAsJsonAsync(url, Comment, _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await author.PutAsJsonAsync(url, Comment, _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await factory.AdminClient.DeleteAsync(url, _ct)).StatusCode);
    }
}
