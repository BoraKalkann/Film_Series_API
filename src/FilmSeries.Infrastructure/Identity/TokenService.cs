using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FilmSeries.Application.Abstractions;
using Microsoft.IdentityModel.Tokens;

namespace FilmSeries.Infrastructure.Identity;

public class TokenService(JwtOptions options) : ITokenService
{
    public const string RoleClaim = "role";

    // Access token geri alınamaz; çalınırsa en fazla bu kadar işe yarar
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    public string CreateAccessToken(string userId, string userName, IEnumerable<string> roles)
    {
        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            options.Issuer,
            options.Audience,
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId),
                new Claim(JwtRegisteredClaimNames.Name, userName),
                .. roles.Select(role => new Claim(RoleClaim, role))
            ],
            notBefore: now,
            expires: now + Lifetime,
            new SigningCredentials(options.SigningKey, SecurityAlgorithms.HmacSha512));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
