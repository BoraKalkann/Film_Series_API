using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace FilmSeries.Tests;

[Collection(ApiCollection.Name)]
public class LinkTests(ApiFactory factory)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private async Task<JsonElement> GetAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url, _ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/hal+json", response.Content.Headers.ContentType?.MediaType);
        return await response.JsonAsync();
    }

    private static string[] Rels(JsonElement resource) =>
        resource.GetProperty("_links").EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray();

    private static string Href(JsonElement resource, string rel) =>
        resource.GetProperty("_links").GetProperty(rel).GetProperty("href").GetString()!;

    [Fact]
    public async Task Kullanici_yalniz_yapabilecegi_islemin_linkini_gorur()
    {
        var url = $"/api/actors/{await factory.AdminClient.CreateActorAsync()}";

        Assert.Equal(["comments", "self"], Rels(await GetAsync(factory.CreateClient(), url)));
        Assert.Equal(["comments", "self"], Rels(await GetAsync(await factory.CreateUserClientAsync(), url)));
        Assert.Equal(["comments", "delete", "self", "update"], Rels(await GetAsync(factory.AdminClient, url)));
    }

    [Fact]
    public async Task Kok_uctan_baslayan_istemci_linkleri_izleyerek_oyuncunun_yorumuna_ulasir()
    {
        var id = await factory.AdminClient.CreateActorAsync();
        var otherId = await factory.AdminClient.CreateActorAsync();
        foreach (var actorId in new[] { id, otherId })
            await factory.AdminClient.PostAsJsonAsync($"/api/comments/{actorId}", new { title = "Başlık", content = $"İçerik {actorId}" }, _ct);
        var client = factory.CreateClient();

        var root = await GetAsync(client, "/api");
        Assert.Equal(["actors", "comments", "films", "login", "refresh", "register", "self"], Rels(root));
        Assert.Equal(["actors", "comments", "films", "logout", "self"], Rels(await GetAsync(factory.AdminClient, "/api")));
        var list = await GetAsync(client, Href(root, "actors"));
        Assert.DoesNotContain("create", Rels(list));
        Assert.Contains("create", Rels(await GetAsync(factory.AdminClient, "/api/actors")));
        var actor = await GetAsync(client, $"/api/actors/{id}");

        var comments = await (await client.GetAsync(Href(actor, "comments"), _ct)).JsonAsync();
        Assert.Equal($"İçerik {id}", Assert.Single(comments.EnumerateArray()).GetProperty("content").GetString());
    }

    [Fact]
    public async Task Sayfa_linkleri_her_oyuncuyu_bir_kez_gezdirir()
    {
        var created = new List<int>();
        for (var i = 0; i < 5; i++)
            created.Add(await factory.AdminClient.CreateActorAsync());
        var client = factory.CreateClient();

        var seen = new List<int>();
        var pages = 0;
        string? url = "/api/actors?pageSize=2";
        while (url is not null)
        {
            var page = await GetAsync(client, url);
            var items = page.GetProperty("_embedded").GetProperty("items").EnumerateArray().ToList();
            Assert.InRange(items.Count, 1, 2);
            Assert.Contains("self", Rels(items[0]));
            Assert.Equal(pages > 0, Rels(page).Contains("prev"));
            seen.AddRange(items.Select(a => a.GetProperty("id").GetInt32()));
            url = Rels(page).Contains("next") ? Href(page, "next") : null;
            pages++;
        }

        Assert.Equal(seen.Count, seen.Distinct().Count());
        Assert.Subset(seen.ToHashSet(), created.ToHashSet());
    }

    [Theory]
    [InlineData("pageSize=51")]
    [InlineData("pageSize=0")]
    [InlineData("page=0")]
    [InlineData("page=2147483647")]
    public async Task Sinir_disi_sayfa_400_doner(string query) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await factory.CreateClient().GetAsync($"/api/actors?{query}", _ct)).StatusCode);
}
