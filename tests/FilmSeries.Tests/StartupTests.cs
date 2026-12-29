using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FilmSeries.Tests;

/// <summary>Ayar bozuksa uygulama açılışta durmalı. Veritabanına bağlanmaz.</summary>
public class StartupTests
{
    [Theory]
    [InlineData("")]          // eksik
    [InlineData("cok-kisa")]  // 64 bayttan kısa
    public void Gecersiz_imza_anahtariyla_uygulama_acilmaz(string signingKey)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Database", "Host=localhost;Database=kullanilmaz");
            builder.UseSetting("JWT:SigningKey", signingKey);
        });

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("JWT:SigningKey", exception.Message);
    }
}
