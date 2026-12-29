using System.Security.Claims;
using FilmSeries.Application;
using FilmSeries.Infrastructure.Identity;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FilmSeries.Api.Security;

public static class CurrentUserExtensions
{
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal) => new(
        principal.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new InvalidOperationException("Token'da sub alanı yok."),
        principal.IsInRole(Roles.Admin));
}
