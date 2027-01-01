using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace FilmSeries.Tests;

[Collection(ApiCollection.Name)]
public class FilmTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.AdminClient;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;


    [Fact]
    public async Task Olmayan_film_icin_okuma_404_doner()
    {
        var url = $"/api/films/{int.MaxValue}";

        var get = await _client.GetAsync(url, _ct);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task Olusturma_201_ve_calisan_Location_doner_Turkce_karakterler_bozulmaz()
    {
        var title = $"Şen naşılşın Bkaiim öğrenci {TestData.Unique()}";
        const string description = "Öğrenmek, Çarık, İzmir, Üzengi";
        var genre = "Korku";
        var releaseDate = "1994-10-14T00:00:00";
        var duration = 10;
        var director = "Orkun ışıtmak";
        var rating = 4.5;

        var response = await _client.PostOnceAsync("/api/films", new { title, description, genre, releaseDate, rating, duration, director });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var get = await _client.GetAsync(response.Headers.Location, _ct);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        var film = await get.JsonAsync();
        Assert.Equal(title, film.GetProperty("title").GetString());
        Assert.Equal(description, film.GetProperty("description").GetString());
        Assert.Equal(genre, film.GetProperty("genre").GetString());
        Assert.StartsWith(releaseDate, film.GetProperty("releaseDate").GetString());
        Assert.Equal(duration, film.GetProperty("duration").GetInt32());
        Assert.Equal(director, film.GetProperty("director").GetString());
        Assert.Equal(rating, film.GetProperty("rating").GetDouble());

    }

    [Fact]
    public async Task Guncelleme_kalici_olur()
    {
        var id = await _client.CreateFilmAsync();
        var title = $"Yeni film {TestData.Unique()}";

        var response = await _client.SendMatchingAsync(HttpMethod.Put, $"/api/films/{id}",
            new { title, description = "Yeni açıklama", genre = "Dram", rating = 9.1, releaseDate = "1994-10-14", duration = 142, director = "Yeni yönetmen" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var film = await (await _client.GetAsync($"/api/films/{id}", _ct)).JsonAsync();
        Assert.Equal(title, film.GetProperty("title").GetString());
        Assert.Equal("Yeni açıklama", film.GetProperty("description").GetString());
        Assert.Equal("Dram", film.GetProperty("genre").GetString());
        Assert.Equal(9.1, film.GetProperty("rating").GetDouble());
        Assert.StartsWith("1994-10-14", film.GetProperty("releaseDate").GetString());
        Assert.Equal(142, film.GetProperty("duration").GetInt32());
        Assert.Equal("Yeni yönetmen", film.GetProperty("director").GetString());
    }

    [Fact]
    public async Task Silinen_film_bir_daha_okunamaz()
    {
        var id = await _client.CreateFilmAsync();

        var response = await _client.SendMatchingAsync(HttpMethod.Delete, $"/api/films/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/films/{id}", _ct)).StatusCode);
    }
}
