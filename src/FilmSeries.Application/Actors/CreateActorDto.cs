using System.ComponentModel.DataAnnotations;

namespace FilmSeries.Application.Actors;

public class CreateActorDto
{
    [Required]
    [MaxLength(150, ErrorMessage = "Name can not be over 150 characters")]
    public string Name { get; set; } = string.Empty;
    [Required]
    [MaxLength(500, ErrorMessage = "Biography can not be over 500 characters")]
    public string Biography { get; set; } = string.Empty;
    public DateTime? BirthDate { get; set; }
}
