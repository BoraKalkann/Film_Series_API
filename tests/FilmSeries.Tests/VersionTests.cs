using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace FilmSeries.Tests;

/// <summary>İki kişi aynı kaydı değiştirirse biri diğerininkini fark etmeden ezememeli.</summary>
[Collection(ApiCollection.Name)]
public class VersionTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.AdminClient;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static object Body(string name) => new { name, biography = "Biyografi" };

    [Fact]
    public async Task Surum_gonderilmezse_428_doner()
    {
        var url = $"/api/actors/{await _client.CreateActorAsync()}";

        var put = await _client.PutAsJsonAsync(url, Body("Ad"), _ct);
        var delete = await _client.DeleteAsync(url, _ct);

        Assert.Equal(HttpStatusCode.PreconditionRequired, put.StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionRequired, delete.StatusCode);
        Assert.Equal("application/problem+json", put.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Eski_surumle_degistirme_ve_silme_412_doner_kayit_degismez()
    {
        var url = $"/api/actors/{await _client.CreateActorAsync()}";
        var old = await _client.ETagAsync(url);
        var first = await _client.SendMatchingAsync(HttpMethod.Put, url, Body("İlk gelen"), old);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var put = await _client.SendMatchingAsync(HttpMethod.Put, url, Body("Geç kalan"), old);
        var delete = await _client.SendMatchingAsync(HttpMethod.Delete, url, etag: old);

        Assert.Equal(HttpStatusCode.PreconditionFailed, put.StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, delete.StatusCode);
        var actor = await (await _client.GetAsync(url, _ct)).JsonAsync();
        Assert.Equal("İlk gelen", actor.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Degisiklik_cevabindaki_surumle_devam_edilebilir()
    {
        var created = await _client.PostOnceAsync("/api/actors", Body("Ad"));
        var url = created.Headers.Location!.ToString();
        var updated = await _client.SendMatchingAsync(HttpMethod.Put, url, Body("Yeni ad"), created.Headers.ETag!.ToString());
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        var deleted = await _client.SendMatchingAsync(HttpMethod.Delete, url, etag: updated.Headers.ETag!.ToString());

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Theory]
    [InlineData("*")]
    [InlineData("bozuk")]
    [InlineData("\"-1\"")]
    [InlineData("\"99999999999999\"")]
    [InlineData("\"")]
    public async Task Taninmayan_surum_412_doner(string etag)
    {
        var url = $"/api/actors/{await _client.CreateActorAsync()}";

        Assert.Equal(HttpStatusCode.PreconditionFailed, (await _client.SendMatchingAsync(HttpMethod.Put, url, Body("Ad"), etag)).StatusCode);
    }

    [Fact]
    public async Task Ayni_surumle_es_zamanli_degisikligi_yalniz_biri_kazanir()
    {
        for (var round = 0; round < 5; round++)
        {
            var url = $"/api/actors/{await _client.CreateActorAsync()}";
            var etag = await _client.ETagAsync(url);

            var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(i => _client.SendMatchingAsync(HttpMethod.Put, url, Body($"Yazan {i}"), etag)));

            var winner = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
            Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.PreconditionFailed));
            var saved = await (await _client.GetAsync(url, _ct)).JsonAsync();
            Assert.Equal((await winner.JsonAsync()).GetProperty("name").GetString(), saved.GetProperty("name").GetString());
        }
    }
}
