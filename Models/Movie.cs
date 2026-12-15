using System.ComponentModel.DataAnnotations;

namespace ASPCoreFirstApp.Models;

public class Movie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du film est obligatoire.")]
    [StringLength(100, MinimumLength = 2,
        ErrorMessage = "Le nom doit contenir entre {2} et {1} caractères.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Veuillez choisir un genre.")]
    public Guid GenreId { get; set; }
    public Genre? Genre { get; set; }

    public bool IsAvailable { get; set; } = true;
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}