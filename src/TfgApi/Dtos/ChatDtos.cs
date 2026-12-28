namespace TfgApi.Dtos;

// Rol: "user" (persona) o "assistant" (asistente)
public record ChatMensaje(string Rol, string Texto);

// RolUsuario: "alumno" u "ofertante"
public record ChatRequest(string? RolUsuario, List<ChatMensaje> Mensajes);

public record ChatResponse(string Respuesta);