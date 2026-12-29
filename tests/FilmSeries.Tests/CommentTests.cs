using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FilmSeries.Domain;
using FilmSeries.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace FilmSeries.Tests;

[Collection(ApiCollection.Name)]
public class CommentTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.AdminClient;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private async Task<HttpResponseMessage> CreateCommentAsync()
    {
        var actorId = await _client.CreateActorAsync();
        var response = await _client.PostAsJsonAsync($"/api/comments/{actorId}",
            new { title = "İlk yorum", content = "Yorum içeriği" }, _ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return response;
    }

    [Fact]
    public async Task Olusturma_201_ve_calisan_Location_doner()
    {
        var response = await CreateCommentAsync();

        Assert.NotNull(response.Headers.Location);
        var get = await _client.GetAsync(response.Headers.Location, _ct);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal("İlk yorum", (await get.JsonAsync()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task Olusturma_zamani_UTC_ve_simdiye_yakindir()
    {
        var response = await CreateCommentAsync();

        var created = await response.JsonAsync();
        var read = await (await _client.GetAsync(response.Headers.Location, _ct)).JsonAsync();
        foreach (var comment in new[] { created, read })
        {
            var createdOn = comment.GetProperty("createdOn").GetString()!;
            Assert.EndsWith("Z", createdOn);
            var time = DateTimeOffset.Parse(createdOn, CultureInfo.InvariantCulture);
            Assert.InRange(time, DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddMinutes(1));
        }
    }

    [Fact]
    public async Task Olmayan_oyuncuya_yorum_400_doner()
    {
        var response = await _client.PostAsJsonAsync($"/api/comments/{int.MaxValue}",
            new { title = "İlk yorum", content = "Yorum içeriği" }, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Guncelleme_kalici_olur()
    {
        var url = (await CreateCommentAsync()).Headers.Location;

        var response = await _client.PutAsJsonAsync(url,
            new { title = "Yeni başlık", content = "Yeni içerik" }, _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var comment = await (await _client.GetAsync(url, _ct)).JsonAsync();
        Assert.Equal("Yeni başlık", comment.GetProperty("title").GetString());
        Assert.Equal("Yeni içerik", comment.GetProperty("content").GetString());
    }

    [Fact]
    public async Task Silme_silinen_yorumu_doner_sonra_404()
    {
        var url = (await CreateCommentAsync()).Headers.Location;

        var response = await _client.DeleteAsync(url, _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("İlk yorum", (await response.JsonAsync()).GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(url, _ct)).StatusCode);
    }

    [Fact]
    public async Task Bes_karakterden_kisa_baslik_400_doner()
    {
        var actorId = await _client.CreateActorAsync();

        var response = await _client.PostAsJsonAsync($"/api/comments/{actorId}",
            new { title = "Kısa", content = "Yorum içeriği" }, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(false)] // hedefsiz
    [InlineData(true)]  // hem oyuncu hem film
    public async Task Veritabani_tek_hedefi_olmayan_yorumu_reddeder(bool bothTargets)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var comment = new Comment { Title = "Kısıt testi", Content = "Kaydedilmemeli", AuthorId = "yok" };
        if (bothTargets)
        {
            comment.Actor = new Actor { Name = $"Oyuncu {TestData.Unique()}" };
            comment.CatalogItem = new Film { Title = $"Film {TestData.Unique()}" };
        }
        context.Comments.Add(comment);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(_ct));

        // Başka bir hata yüzünden değil, tam bu kısıt yüzünden reddedilmeli
        Assert.Equal("CK_Comments_TekHedef", Assert.IsType<PostgresException>(exception.InnerException).ConstraintName);
    }
}
