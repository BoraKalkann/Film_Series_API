using System.Net;
using System.Net.Http.Json;
using FilmSeries.Api.Security;
using FilmSeries.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FilmSeries.Tests;

[Collection(ApiCollection.Name)]
public class AbuseTests(ApiFactory factory)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private Task<HttpResponseMessage> RegisterAsync(HttpClient client, string username, string email, string password = ApiFactory.Password) =>
        client.PostAsJsonAsync("/api/account/register", new { username, email, password }, _ct);

    private Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password) =>
        client.PostAsJsonAsync("/api/account/login", new { username, password }, _ct);

    [Theory]
    [InlineData("RateLimits:LoginPerIpIn5Minutes", false)]
    [InlineData("RateLimits:LoginPerAccountInHour", true)]
    public async Task Giris_denemesi_siniri_asinca_429_doner(string limit, bool sameAccount)
    {
        // Factory'nin kendi admin girişi de bir deneme sayılır; bu yüzden admin kapalı
        await using var limited = new ApiFactory((limit, "3"), ("Admin:UserName", ""));
        await limited.InitializeAsync();
        var client = limited.CreateClient();
        await RegisterAsync(client, "hedef", "hedef@example.com");

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, sameAccount ? "HEDEF" : $"deneme{i}", "Yanlis-Parola-1")).StatusCode);

        // Doğru parola da geçmemeli, yoksa sınır tahmini durdurmaz
        var response = await LoginAsync(client, "hedef", ApiFactory.Password);
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.NotNull(response.Headers.RetryAfter);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public void Ayni_IPv6_agindaki_adresler_tek_istemci_sayilir()
    {
        Assert.Equal(RateLimits.ClientKey(IPAddress.Parse("2001:db8:1:2::1")), RateLimits.ClientKey(IPAddress.Parse("2001:db8:1:2:ffff::9")));
        Assert.NotEqual(RateLimits.ClientKey(IPAddress.Parse("2001:db8:1:2::1")), RateLimits.ClientKey(IPAddress.Parse("2001:db8:1:3::1")));
        Assert.Equal(RateLimits.ClientKey(IPAddress.Parse("1.2.3.4")), RateLimits.ClientKey(IPAddress.Parse("::ffff:1.2.3.4")));
        Assert.NotEqual(RateLimits.ClientKey(IPAddress.Parse("1.2.3.4")), RateLimits.ClientKey(IPAddress.Parse("1.2.3.5")));
    }

    [Theory]
    [InlineData("Q1W2E3R4T5Y6", "PasswordTooCommon")]
    [InlineData("x-{ad}-12345", "PasswordContainsUserName")]
    public async Task Tahmin_edilir_parola_reddedilir(string password, string code)
    {
        var username = $"zayif{TestData.Unique()}";

        var response = await RegisterAsync(factory.CreateClient(), username, $"{username}@example.com", password.Replace("{ad}", username));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.JsonAsync()).GetProperty("errors").TryGetProperty(code, out _));
    }

    [Fact]
    public async Task Ayni_epostayla_es_zamanli_kayitta_tek_hesap_olusur()
    {
        var email = $"{TestData.Unique()}@example.com";
        var client = factory.CreateClient();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => RegisterAsync(client, $"yaris{i}{TestData.Unique()}", email)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task Admin_adini_onceden_alan_kisi_admin_olmaz()
    {
        await using var fresh = new ApiFactory(("Admin:UserName", ""));
        await fresh.InitializeAsync();
        await RegisterAsync(fresh.CreateClient(), "patron", "patron@example.com");
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Admin:UserName"] = "patron",
            ["Admin:Email"] = "gercek@example.com",
            ["Admin:Password"] = ApiFactory.Password
        }).Build();

        await Assert.ThrowsAsync<InvalidOperationException>(() => fresh.Services.SeedAdminAsync(configuration));

        using var scope = fresh.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<UserManager<User>>().GetUsersInRoleAsync(Roles.Admin));
    }

    [Fact]
    public async Task Cok_buyuk_istek_413_doner()
    {
        // Gövde sınırını gerçek sunucu uygular, bellekteki test sunucusu uygulamaz
        await using var real = new ApiFactory(("Admin:UserName", ""));
        real.UseKestrel(0);
        await real.InitializeAsync();

        var response = await LoginAsync(real.CreateClient(), "ad", new string('x', 70_000));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/actors")]
    [InlineData("/api/actors/2147483647")]
    public async Task Guvenlik_basliklari_hata_cevabinda_da_var(string url)
    {
        var response = await factory.CreateClient().GetAsync(url, _ct);

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }
}
