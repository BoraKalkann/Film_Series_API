using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FilmSeries.Tests;

[Collection(ApiCollection.Name)]
public class AccountTests(ApiFactory factory)
{
    private const string Password = "Parola-Test-123!";

    private readonly HttpClient _client = factory.CreateClient();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private Task<HttpResponseMessage> RegisterAsync(string username, string password = Password) =>
        _client.PostAsJsonAsync("/api/account/register",
            new { username, email = $"{username}@example.com", password }, _ct);

    private Task<HttpResponseMessage> LoginAsync(string username, string password = Password) =>
        _client.PostAsJsonAsync("/api/account/login", new { username, password }, _ct);

    [Fact]
    public async Task Kayit_kullanici_adi_eposta_ve_token_doner()
    {
        var username = $"kayit{TestData.Unique()}";

        var response = await RegisterAsync(username);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var account = await response.JsonAsync();
        Assert.Equal(username, account.GetProperty("userName").GetString());
        Assert.Equal($"{username}@example.com", account.GetProperty("email").GetString());
        Assert.False(string.IsNullOrEmpty(account.GetProperty("token").GetString()));
    }

    [Fact]
    public async Task Giris_kullanici_adinda_buyuk_kucuk_harfe_bakmaz()
    {
        var username = $"Emre{TestData.Unique()}";
        await RegisterAsync(username);

        var response = await LoginAsync(username.ToLowerInvariant());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(username, (await response.JsonAsync()).GetProperty("userName").GetString());
    }

    [Fact]
    public async Task Yanlis_parola_ve_olmayan_kullanici_ayni_cevabi_alir()
    {
        var username = $"giris{TestData.Unique()}";
        await RegisterAsync(username);

        var wrongPassword = await LoginAsync(username, "Yanlis-Parola-123!");
        var unknownUser = await LoginAsync($"yok{TestData.Unique()}");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownUser.StatusCode);
        Assert.Equal(
            (await wrongPassword.JsonAsync()).GetProperty("title").GetString(),
            (await unknownUser.JsonAsync()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task Ayni_kullanici_adi_farkli_harf_buyuklugunde_reddedilir()
    {
        var username = $"Tekrar{TestData.Unique()}";
        await RegisterAsync(username);

        var response = await RegisterAsync(username.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Kisa_parola_400_doner_ve_ic_detay_sizdirmaz()
    {
        var response = await RegisterAsync($"kisa{TestData.Unique()}", "Aa1!");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(_ct);
        Assert.DoesNotContain("Exception", body);
        Assert.DoesNotContain("   at ", body);
        Assert.DoesNotContain("stackTrace", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Giristen_donen_token_kabul_edilir_imzasi_bozuk_olan_reddedilir()
    {
        var username = $"token{TestData.Unique()}";
        await RegisterAsync(username);
        var token = (await (await LoginAsync(username)).JsonAsync()).GetProperty("token").GetString()!;

        // İmzanın ilk karakterini değiştir (son karakterin bazı bitleri kullanılmadığı için güvenilmez)
        var start = token.LastIndexOf('.') + 1;
        var tampered = token[..start] + (token[start] == 'A' ? 'B' : 'A') + token[(start + 1)..];

        Assert.True((await AuthenticateAsync(token)).Succeeded);
        Assert.False((await AuthenticateAsync(tampered)).Succeeded);
    }

    // Henüz yetki isteyen endpoint yok; bu yüzden JWT middleware'in kullandığı handler doğrudan çağrılır
    private async Task<AuthenticateResult> AuthenticateAsync(string token)
    {
        using var scope = factory.Services.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Headers.Authorization = $"Bearer {token}";
        return await context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
    }
}
