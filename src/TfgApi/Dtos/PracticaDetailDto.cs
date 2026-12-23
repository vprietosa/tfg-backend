namespace TfgApi.Dtos;

public record PracticaDetailDto(
    int Id,
    string Ciudad,
    string OfertanteNombre,
    string TipoOfertante,
    string DescripcionCorta,
    string? DescripcionLarga,
    int NumeroDias,
    string Horario,
    bool Activa,
    DateTime FechaCreacion,
    int? EmpresaId,
    int? AutonomoId
);