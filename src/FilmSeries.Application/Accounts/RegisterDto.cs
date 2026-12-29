using System.ComponentModel.DataAnnotations;

namespace FilmSeries.Application.Accounts;

public class RegisterDto
{
    [Required]
    [MaxLength(64)]
    public string Username { get; set; } = string.Empty;
    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string Email { get; set; } = string.Empty;
    [Required]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}
