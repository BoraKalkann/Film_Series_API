using System.ComponentModel.DataAnnotations;

namespace FilmSeries.Application.Accounts;

public class LoginDto
{
    [Required]
    public string Username { get; set; } = string.Empty;
    [Required]
    public string Password { get; set; } = string.Empty;
}
