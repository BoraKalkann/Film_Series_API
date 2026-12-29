using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using FilmSeries.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace FilmSeries.Tests;

/// <summary>Uygulamayı gerçek PostgreSQL üzerinde ayağa kaldırır. Her test koşusu kendi veritabanını açar ve sonunda siler.</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminName = "yonetici";
    public const string Password = "Parola-Test-123!";

    // Testlerin hepsi tek adresten gelir; sınırları deneyen testler kendi factory'sini küçük sayılarla kurar
    private readonly Dictionary<string, string> _settings = new()
    {
        ["Admin:UserName"] = AdminName,
        ["Admin:Email"] = "yonetici@example.com",
        ["Admin:Password"] = Password,
        ["RateLimits:LoginPerIpIn5Minutes"] = "10000",
        ["RateLimits:RegisterPerIpInHour"] = "10000",
        ["RateLimits:RefreshPerIpInMinute"] = "10000",
        ["RateLimits:AllPerIpInMinute"] = "10000"
    };

    public ApiFactory() => ClientOptions.BaseAddress = new Uri("https://localhost");

    internal ApiFactory(params (string Key, string Value)[] settings) : this()
    {
        foreach (var (key, value) in settings)
            _settings[key] = value;
    }

    /// <summary>Admin olarak giriş yapmış istemci.</summary>
    public HttpClient AdminClient { get; private set; } = null!;

    private readonly string _database = $"filmseries_test_{Guid.NewGuid():N}";
    private string? _server;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Development değil: geliştiricinin user-secrets ayarları testlere karışmasın
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", ConnectionString);
        foreach (var (key, value) in _settings)
            builder.UseSetting(key, value);
        builder.UseSetting("JWT:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)));
    }

    private string ConnectionString => new NpgsqlConnectionStringBuilder(_server) { Database = _database }.ConnectionString;

    public async ValueTask InitializeAsync()
    {
        _server = Environment.GetEnvironmentVariable("TEST_DATABASE");
        if (string.IsNullOrWhiteSpace(_server))
            throw new InvalidOperationException(
                "TEST_DATABASE ortam değişkeni eksik. Database içermeyen bir PostgreSQL bağlantı cümlesi ver, " +
                "örnek: Host=localhost;Port=5432;Username=postgres;Password=...");

        // Uygulama açılırken admini oluşturur; tablolar ondan önce hazır olmalı
        await using (var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(ConnectionString).Options))
            await context.Database.MigrateAsync();

        AdminClient = CreateClient();
        if (_settings["Admin:UserName"] != "")
            await AdminClient.SignInAsync("login", new { username = AdminName, password = Password });
    }

    /// <summary>Yeni bir kullanıcı kaydeder ve onun adına giriş yapmış istemciyi döner.</summary>
    public async Task<HttpClient> CreateUserClientAsync()
    {
        var client = CreateClient();
        var username = $"uye{TestData.Unique()}";
        await client.SignInAsync("register", new { username, email = $"{username}@example.com", password = Password });
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (string.IsNullOrWhiteSpace(_server))
            return;

        await using var connection = new NpgsqlConnection(
            new NpgsqlConnectionStringBuilder(_server) { Database = "postgres" }.ConnectionString);
        await connection.OpenAsync();
        // Ad bizim ürettiğimiz GUID; DROP DATABASE parametre kabul etmiyor
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS {_database} WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}

public static class TestData
{
    /// <summary>Testler aynı veritabanını paylaştığı için her test kendi adlarını üretir.</summary>
    public static string Unique() => Guid.NewGuid().ToString("N")[..8];

    public static async Task SignInAsync(this HttpClient client, string action, object body)
    {
        var response = await client.PostAsJsonAsync($"/api/account/{action}", body, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", (await response.JsonAsync()).GetProperty("token").GetString());
    }

    public static async Task<int> CreateActorAsync(this HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/actors",
            new { name = $"Oyuncu {Unique()}", biography = "Test biyografisi" },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.JsonAsync()).GetProperty("id").GetInt32();
    }

    public static Task<JsonElement> JsonAsync(this HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
}
