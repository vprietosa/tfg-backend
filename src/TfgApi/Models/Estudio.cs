using System.ComponentModel.DataAnnotations;

namespace TfgApi.Models;

public class Estudio
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Nombre { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public string Nivel { get; set; } = null!;

    [MaxLength(100)]
    public string? FamiliaProfesional { get; set; }

    public int? DuracionHoras { get; set; }

    [MaxLength(500)]
    public string? UrlInfo { get; set; }
}