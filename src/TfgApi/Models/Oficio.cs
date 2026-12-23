using System.ComponentModel.DataAnnotations;

namespace TfgApi.Models;

public class Oficio
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Nombre { get; set; } = null!;

    [MaxLength(500)]
    public string? Descripcion { get; set; }
}