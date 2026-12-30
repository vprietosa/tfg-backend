namespace TfgApi.Dtos;

public record SolicitudResponse(
    int Id,
    int AlumnoId,
    int PracticaId,
    string Estado,
    DateTime FechaCreacion,
    DateTime? FechaInicio,
    DateTime? FechaFin,
    string? Ciudad,
    int? Puntuacion,
    string? Valoracion,
    int? EmpresaId,
    int? AutonomoId,
    string DescripcionPractica,
    int NumeroDias,
    int? OficioId,
    string? OficioNombre
);