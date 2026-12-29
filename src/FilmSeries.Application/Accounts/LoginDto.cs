using System.ComponentModel.DataAnnotations;

namespace FilmSeries.Application.Accounts;

public class LoginDto
{
    [Required]
    [MaxLength(64)]
    public string Username { get; set; } = string.Empty;
    // Üst sınır: çok uzun parolayı hash'letmek ucuz bir yük saldırısı olur
    [Required]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}
