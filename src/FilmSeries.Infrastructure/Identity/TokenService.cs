using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FilmSeries.Application.Abstractions;
using Microsoft.IdentityModel.Tokens;

namespace FilmSeries.Infrastructure.Identity;

public class TokenService(JwtOptions options) : ITokenService
{
    public string CreateToken(string userName, string email)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Email, email),
                new Claim(JwtRegisteredClaimNames.GivenName, userName)
            ]),
            Expires = DateTime.UtcNow.AddDays(7),
            SigningCredentials = new SigningCredentials(options.SigningKey, SecurityAlgorithms.HmacSha512),
            Issuer = options.Issuer,
            Audience = options.Audience
        };
        var handler = new JwtSecurityTokenHandler();
        return handler.WriteToken(handler.CreateToken(descriptor));
    }
}
