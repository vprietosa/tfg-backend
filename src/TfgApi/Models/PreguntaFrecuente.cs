using System.ComponentModel.DataAnnotations;

namespace TfgApi.Models;

public class PreguntaFrecuente
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(300)]
    public string Pregunta { get; set; } = null!;

    [Required]
    [MaxLength(2000)]
    public string Respuesta { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string Categoria { get; set; } = null!;

    [Required]
    [MaxLength(20)]
    public string Rol { get; set; } = "todos";

    public int Orden { get; set; }

    public bool Activa { get; set; } = true;
}