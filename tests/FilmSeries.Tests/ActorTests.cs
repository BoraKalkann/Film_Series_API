using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace FilmSeries.Tests;

[Collection(ApiCollection.Name)]
public class ActorTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.AdminClient;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Olusturma_201_ve_calisan_Location_doner_Turkce_karakterler_bozulmaz()
    {
        var name = $"Şener Şen {TestData.Unique()}";
        const string biography = "Çığ, öğüt, İstanbul, ışık";

        var response = await _client.PostOnceAsync("/api/actors", new { name, biography });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var get = await _client.GetAsync(response.Headers.Location, _ct);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        var actor = await get.JsonAsync();
        Assert.Equal(name, actor.GetProperty("name").GetString());
        Assert.Equal(biography, actor.GetProperty("biography").GetString());
    }

    [Theory]
    [InlineData("1941-12-26")]
    [InlineData("1941-12-26T00:00:00")]
    [InlineData("1941-12-26T00:00:00Z")]
    public async Task Dogum_tarihi_her_bicimde_ayni_gun_olarak_doner(string birthDate)
    {
        var response = await _client.PostOnceAsync("/api/actors",
            new { name = $"Oyuncu {TestData.Unique()}", biography = "Test biyografisi", birthDate });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.JsonAsync();
        var read = await (await _client.GetAsync(response.Headers.Location, _ct)).JsonAsync();
        Assert.StartsWith("1941-12-26T00:00:00", created.GetProperty("birthDate").GetString());
        Assert.StartsWith("1941-12-26T00:00:00", read.GetProperty("birthDate").GetString());
    }

    [Fact]
    public async Task Guncelleme_kalici_olur()
    {
        var id = await _client.CreateActorAsync();
        var name = $"Yeni ad {TestData.Unique()}";

        var response = await _client.SendMatchingAsync(HttpMethod.Put, $"/api/actors/{id}",
            new { name, biography = "Yeni biyografi", birthDate = "1950-01-02" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var actor = await (await _client.GetAsync($"/api/actors/{id}", _ct)).JsonAsync();
        Assert.Equal(name, actor.GetProperty("name").GetString());
        Assert.Equal("Yeni biyografi", actor.GetProperty("biography").GetString());
        Assert.StartsWith("1950-01-02", actor.GetProperty("birthDate").GetString());
    }

    [Fact]
    public async Task Olmayan_oyuncu_icin_okuma_guncelleme_ve_silme_404_doner()
    {
        var url = $"/api/actors/{int.MaxValue}";

        var get = await _client.GetAsync(url, _ct);
        var put = await _client.SendMatchingAsync(HttpMethod.Put, url, new { name = "Ad", biography = "Biyografi" }, "\"1\"");
        var delete = await _client.SendMatchingAsync(HttpMethod.Delete, url, etag: "\"1\"");

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [Fact]
    public async Task Adsiz_oyuncu_400_doner()
    {
        var response = await _client.PostOnceAsync("/api/actors", new { biography = "Test biyografisi" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Yorumlu_oyuncu_silinince_yorumlari_da_silinir()
    {
        var id = await _client.CreateActorAsync();
        var comment = await _client.PostAsJsonAsync($"/api/comments/{id}",
            new { title = "Harika oyuncu", content = "Her rolü iyi" }, _ct);
        Assert.Equal(HttpStatusCode.Created, comment.StatusCode);

        var response = await _client.SendMatchingAsync(HttpMethod.Delete, $"/api/actors/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(comment.Headers.Location, _ct)).StatusCode);
    }
}
