using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace FilmSeries.Infrastructure.Identity;

public record JwtOptions(string Issuer, string Audience, SymmetricSecurityKey SigningKey)
{
    // HS512 için anahtar en az özet uzunluğu kadar (64 bayt) olmalı
    private const int MinKeyBytes = 64;

    /// <summary>Ayar eksikse uygulama ilk istekte değil, açılışta ve sebebini söyleyerek durur.</summary>
    public static JwtOptions FromConfiguration(IConfiguration configuration)
    {
        var key = Encoding.UTF8.GetBytes(Required(configuration, "JWT:SigningKey"));
        if (key.Length < MinKeyBytes)
            throw new InvalidOperationException($"JWT:SigningKey en az {MinKeyBytes} bayt olmalı.");

        return new JwtOptions(
            Required(configuration, "JWT:Issuer"),
            Required(configuration, "JWT:Audience"),
            new SymmetricSecurityKey(key));
    }

    internal static string Required(IConfiguration configuration, string name) =>
        configuration[name] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"{name} ayarı eksik. Kurulum için README'ye bak.");
}
