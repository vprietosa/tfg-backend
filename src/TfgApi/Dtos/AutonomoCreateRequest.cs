namespace TfgApi.Dtos;

public record AutonomoCreateRequest(
    string Nombre,
    string Apellidos,
    string Oficio,
    string Ciudad,
    string Email,
    string PasswordHash,
    string? Telefono,
    string? Descripcion
);