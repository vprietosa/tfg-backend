namespace TfgApi.Dtos;

public record EmpresaCreateRequest(
    string NombreEmpresa,
    string Direccion,
    string Ciudad,
    string Email,
    string PasswordHash,
    string? Telefono,
    string? DescripcionEmpresa
);
