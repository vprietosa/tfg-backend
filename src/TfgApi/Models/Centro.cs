using System.ComponentModel.DataAnnotations;

namespace TfgApi.Models;

public class Centro
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Nombre { get; set; } = null!;

    [Required]
    [MaxLength(20)]
    public string Titularidad { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public string Provincia { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string Localidad { get; set; } = null!;

    [MaxLength(500)]
    public string? Web { get; set; }
}