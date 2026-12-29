using System.Net;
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
    private readonly string _database = $"filmseries_test_{Guid.NewGuid():N}";
    private string? _server;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Development değil: geliştiricinin user-secrets ayarları testlere karışmasın
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database",
            new NpgsqlConnectionStringBuilder(_server) { Database = _database }.ConnectionString);
        builder.UseSetting("JWT:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)));
    }

    public async ValueTask InitializeAsync()
    {
        _server = Environment.GetEnvironmentVariable("TEST_DATABASE");
        if (string.IsNullOrWhiteSpace(_server))
            throw new InvalidOperationException(
                "TEST_DATABASE ortam değişkeni eksik. Database içermeyen bir PostgreSQL bağlantı cümlesi ver, " +
                "örnek: Host=localhost;Port=5432;Username=postgres;Password=...");

        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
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
