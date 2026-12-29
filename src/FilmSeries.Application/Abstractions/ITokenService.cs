namespace FilmSeries.Application.Abstractions;

public interface ITokenService
{
    string CreateToken(string userName, string email);
}
