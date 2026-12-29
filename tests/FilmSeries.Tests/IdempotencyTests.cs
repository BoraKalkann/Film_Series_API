using System.Net;
using System.Net.Http.Json;
using FilmSeries.Infrastructure.Identity;
using FilmSeries.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FilmSeries.Tests;

/// <summary>Cevabı alamayıp isteği tekrar gönderen istemci ikinci bir kayıt açmamalı.</summary>
[Collection(ApiCollection.Name)]
public class IdempotencyTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.AdminClient;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly string _name = $"Tek {TestData.Unique()}";
    private readonly string _key = Guid.NewGuid().ToString();

    private object Body => new { name = _name, biography = "Biyografi" };

    private async Task<T> QueryAsync<T>(Func<ApplicationDbContext, Task<T>> query)
    {
        using var scope = factory.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    private Task<int> CountAsync() => QueryAsync(db => db.Actors.CountAsync(a => a.Name == _name, _ct));

    [Fact]
    public async Task Anahtarsiz_ya_da_cok_uzun_anahtarli_istek_400_doner()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/actors", Body, _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostOnceAsync("/api/actors", Body, new string('a', 101))).StatusCode);
        Assert.Equal(0, await CountAsync());
    }

    [Fact]
    public async Task Tekrar_gonderilen_istek_ilk_cevabin_aynisini_alir()
    {
        var first = await _client.PostOnceAsync("/api/actors", Body, _key);
        var second = await _client.PostOnceAsync("/api/actors", Body, _key);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.False(first.Headers.Contains("Idempotent-Replayed"));
        Assert.True(second.Headers.Contains("Idempotent-Replayed"));
        Assert.Equal(first.Headers.Location, second.Headers.Location);
        Assert.Equal(first.Headers.ETag, second.Headers.ETag);
        Assert.Equal(first.Content.Headers.ContentType, second.Content.Headers.ContentType);
        Assert.Equal(await first.Content.ReadAsStringAsync(_ct), await second.Content.ReadAsStringAsync(_ct));
        Assert.Equal(1, await CountAsync());
    }

    [Fact]
    public async Task Es_zamanli_ayni_istekler_tek_kayit_acar()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => _client.PostOnceAsync("/api/actors", Body, _key)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        Assert.Single(responses.Select(r => r.Headers.Location).Distinct());
        Assert.Single(responses, r => !r.Headers.Contains("Idempotent-Replayed"));
        Assert.Equal(1, await CountAsync());
    }

    [Fact]
    public async Task Ayni_anahtar_farkli_govdeyle_422_doner()
    {
        await _client.PostOnceAsync("/api/actors", Body, _key);

        var response = await _client.PostOnceAsync("/api/actors", new { name = _name, biography = "Başka" }, _key);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(1, await CountAsync());
    }

    [Fact]
    public async Task Basarisiz_istek_anahtari_harcamaz()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostOnceAsync("/api/actors", new { name = "" }, _key)).StatusCode);

        Assert.Equal(HttpStatusCode.Created, (await _client.PostOnceAsync("/api/actors", Body, _key)).StatusCode);
    }

    [Fact]
    public async Task Baskasinin_ayni_anahtari_onun_cevabini_getirmez()
    {
        var username = $"admin{TestData.Unique()}";
        var other = factory.CreateClient();
        await other.SignInAsync("register", new { username, email = $"{username}@example.com", password = ApiFactory.Password });
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            await users.AddToRoleAsync((await users.FindByNameAsync(username))!, Roles.Admin);
        }
        await other.SignInAsync("login", new { username, password = ApiFactory.Password });

        var mine = await _client.PostOnceAsync("/api/actors", Body, _key);
        var theirs = await other.PostOnceAsync("/api/actors", Body, _key);

        Assert.Equal(HttpStatusCode.Created, theirs.StatusCode);
        Assert.NotEqual(mine.Headers.Location, theirs.Headers.Location);
    }

    [Fact]
    public async Task Suresi_dolan_anahtar_yeniden_kullanilabilir()
    {
        var first = await _client.PostOnceAsync("/api/actors", Body, _key);
        var yesterday = DateTime.UtcNow.AddHours(-25);
        await QueryAsync(db => db.IdempotencyRecords.Where(r => r.Key == _key)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.CreatedOn, yesterday), _ct));

        var second = await _client.PostOnceAsync("/api/actors", Body, _key);

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.NotEqual(first.Headers.Location, second.Headers.Location);
    }
}
