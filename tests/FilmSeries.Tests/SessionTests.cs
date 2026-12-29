using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FilmSeries.Infrastructure.Identity;
using FilmSeries.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace FilmSeries.Tests;

[Collection(ApiCollection.Name)]
public class SessionTests(ApiFactory factory)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    // Cookie'leri test elle taşır: eski token'ı yeniden göndermek ancak böyle denenir
    private readonly HttpClient _client = factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = false
    });

    private async Task<string> StartSessionAsync()
    {
        var username = $"oturum{TestData.Unique()}";
        var response = await _client.PostAsJsonAsync("/api/account/register",
            new { username, email = $"{username}@example.com", password = ApiFactory.Password }, _ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Cookie(response);
    }

    private Task<HttpResponseMessage> PostAsync(string action, string cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/account/{action}");
        request.Headers.Add("Cookie", cookie);
        return _client.SendAsync(request, _ct);
    }

    private static string Cookie(HttpResponseMessage response) => response.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

    [Fact]
    public async Task Refresh_token_yalniz_korumali_cookiede_gider()
    {
        var username = $"cerez{TestData.Unique()}";
        var response = await _client.PostAsJsonAsync("/api/account/register",
            new { username, email = $"{username}@example.com", password = ApiFactory.Password }, _ct);

        var cookie = response.Headers.GetValues("Set-Cookie").Single();
        Assert.StartsWith("__Host-refresh=", cookie);
        foreach (var flag in new[] { "httponly", "secure", "samesite=strict", "path=/" })
            Assert.Contains(flag, cookie, StringComparison.OrdinalIgnoreCase);
        Assert.True(response.Headers.CacheControl?.NoStore);

        var token = Cookie(response).Split('=')[1];
        Assert.DoesNotContain(token.Split('.')[1], await response.Content.ReadAsStringAsync(_ct));
    }

    [Fact]
    public async Task Kullanilmis_token_tekrar_gelirse_oturum_herkese_kapanir()
    {
        var first = await StartSessionAsync();
        var refreshed = await PostAsync("refresh", first);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var second = Cookie(refreshed);
        Assert.NotEqual(first, second);

        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync("refresh", first)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync("refresh", second)).StatusCode);
    }

    [Fact]
    public async Task Ayni_tokenla_es_zamanli_yenilemeyi_yalniz_biri_kazanir()
    {
        for (var round = 0; round < 5; round++)
        {
            var cookie = await StartSessionAsync();

            var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => PostAsync("refresh", cookie)));

            Assert.All(responses, r => Assert.True(r.StatusCode is HttpStatusCode.OK or HttpStatusCode.Unauthorized, r.StatusCode.ToString()));
            var winners = responses.Where(r => r.StatusCode == HttpStatusCode.OK).ToList();
            Assert.True(winners.Count <= 1, $"{winners.Count} istek kazandı");
            // Kaybedenler çalınma sayıldığı için kazananın token'ı da ölmüş olmalı
            foreach (var winner in winners)
                Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync("refresh", Cookie(winner))).StatusCode);
        }
    }

    [Fact]
    public async Task Cikis_yapinca_refresh_token_olur()
    {
        var cookie = await StartSessionAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync("logout", cookie)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync("refresh", cookie)).StatusCode);
    }

    [Fact]
    public async Task Suresi_dolan_oturum_yenilenmez()
    {
        var cookie = await StartSessionAsync();
        var id = Guid.ParseExact(cookie.Split('=')[1].Split('.')[0], "N");
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Sessions.Where(s => s.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.ExpiresOn, DateTime.UtcNow.AddSeconds(-1)), _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync("refresh", cookie)).StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("bozuk")]
    [InlineData("a.b.c")]
    [InlineData("00000000000000000000000000000000.zz")]
    public async Task Bozuk_refresh_token_401_doner(string token) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync("refresh", $"__Host-refresh={token}")).StatusCode);

    [Fact]
    public async Task Suresi_dolan_ya_da_baska_yerden_gelen_access_token_reddedilir()
    {
        var jwt = factory.Services.GetRequiredService<JwtOptions>();
        string Create(string issuer, DateTime expires) => new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer, jwt.Audience, [new("sub", "1"), new("role", "Admin")], expires.AddMinutes(-10), expires,
            new SigningCredentials(jwt.SigningKey, SecurityAlgorithms.HmacSha512)));

        async Task<HttpStatusCode> DeleteWithAsync(string token)
        {
            var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/actors/{int.MaxValue}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Add("If-Match", "\"1\"");
            return (await _client.SendAsync(request, _ct)).StatusCode;
        }

        // Önce token üretiminin kendisi doğru mu: geçerli olan yetkiyi geçip 404 almalı
        Assert.Equal(HttpStatusCode.NotFound, await DeleteWithAsync(Create(jwt.Issuer, DateTime.UtcNow.AddMinutes(5))));
        Assert.Equal(HttpStatusCode.Unauthorized, await DeleteWithAsync(Create(jwt.Issuer, DateTime.UtcNow.AddMinutes(-2))));
        Assert.Equal(HttpStatusCode.Unauthorized, await DeleteWithAsync(Create("baskasi", DateTime.UtcNow.AddMinutes(5))));
    }
}
