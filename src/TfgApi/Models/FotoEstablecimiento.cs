using System.ComponentModel.DataAnnotations;

namespace TfgApi.Models;

public class FotoEstablecimiento
{
    [Key]
    public int Id { get; set; }

    public int? EmpresaId { get; set; }

    public int? AutonomoId { get; set; }

    [Required]
    [MaxLength(2000)]
    public string Url { get; set; } = null!;

    [MaxLength(200)]
    public string? Titulo { get; set; }

    public DateTime FechaSubida { get; set; }
}