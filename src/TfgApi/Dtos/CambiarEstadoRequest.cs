namespace TfgApi.Dtos;

public record CambiarEstadoRequest(string Estado, int? Puntuacion = null, string? Valoracion = null);