using System.ComponentModel.DataAnnotations;

namespace FilmSeries.Application.Films;

public class CreateFilmDto
{
    [Required]
    [MaxLength(150, ErrorMessage = "Title can not be over 150 characters")]
    public string Title { get; set; } = string.Empty;
    [Required]
    [MaxLength(2000, ErrorMessage = "Description can not be over 2000 characters")]
    public string Description { get; set; } = string.Empty;
    [Required]
    [MaxLength(50, ErrorMessage = "Genre can not be over 50 characters")]
    public string Genre { get; set; } = string.Empty;
    [Range(0.1, 10.0)]
    public decimal Rating { get; set; }
    public DateTime? ReleaseDate { get; set; }
    [Range(1,300)]
    public int Duration { get; set; }
    [Required]
    [MaxLength(150, ErrorMessage = "Director can not be over 150 characters")]
    public string Director { get; set; } = string.Empty;
}
