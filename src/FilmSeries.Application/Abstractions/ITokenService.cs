namespace FilmSeries.Application.Abstractions;

public interface ITokenService
{
    string CreateAccessToken(string userId, string userName, IEnumerable<string> roles);
}
