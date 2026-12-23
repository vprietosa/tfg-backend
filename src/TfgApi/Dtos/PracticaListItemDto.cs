namespace TfgApi.Dtos;

public record PracticaListItemDto(
    int Id,
    string Ciudad,
    string ComunidadAutonoma,
    int? EmpresaId,
    int? AutonomoId,
    string OfertanteNombre,
    string TipoOfertante, // "Empresa" o "Autonomo"
    string DescripcionCorta,
    int NumeroDias,
    bool Activa,
    DateTime FechaCreacion,
    int? OficioId,
    string? OficioNombre
);