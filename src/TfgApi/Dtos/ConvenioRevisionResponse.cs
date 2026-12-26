namespace TfgApi.Dtos;

public record ApartadoRevision(int Id, string Nombre, string Estado, string Comentario);

public record ConvenioRevisionResponse(
    bool EsConvenio,
    bool Completo,
    string Resumen,
    List<ApartadoRevision> Apartados,
    List<string> Advertencias);