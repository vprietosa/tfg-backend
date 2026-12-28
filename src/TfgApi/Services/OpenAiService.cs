using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using TfgApi.Dtos;

namespace TfgApi.Services;

public class OpenAiService
{
    private readonly HttpClient _http;
    private readonly string _model;
    private readonly string? _apiKey;

    public OpenAiService(HttpClient http, IConfiguration config)
    {
        _http = http;
        _model = config["OpenAI:Model"] ?? "gpt-4.1-mini";
        _apiKey = config["OpenAI:ApiKey"];

        _http.BaseAddress = new Uri(config["OpenAI:BaseUrl"] ?? "https://api.openai.com/v1/");
        _http.Timeout = TimeSpan.FromSeconds(90);

        if (!string.IsNullOrWhiteSpace(_apiKey))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
    }

    // Unas instrucciones y un contenido; la respuesta llega en formato JSON (como texto). Se usa en la revisión de convenios.
    public Task<string> CompletarJsonAsync(string instrucciones, string contenido, CancellationToken ct = default)
    {
        var mensajes = new object[]
        {
            new { role = "system", content = instrucciones },
            new { role = "user", content = contenido }
        };

        return EnviarAsync(mensajes, json: true, temperatura: 0, ct);
    }

    // Unas instrucciones y el historial de la conversación; la respuesta llega como texto. Se usa en el chat.
    public Task<string> CompletarChatAsync(string instrucciones, IEnumerable<ChatMensaje> historial, CancellationToken ct = default)
    {
        var mensajes = new List<object> { new { role = "system", content = instrucciones } };
        mensajes.AddRange(historial.Select(m => (object)new { role = m.Rol, content = m.Texto }));

        return EnviarAsync(mensajes.ToArray(), json: false, temperatura: 0.3, ct);
    }

    private async Task<string> EnviarAsync(object[] mensajes, bool json, double temperatura, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
            throw new InvalidOperationException("Falta la clave OpenAI:ApiKey en la configuración.");

        object body = json
            ? new { model = _model, temperature = temperatura, response_format = new { type = "json_object" }, messages = mensajes }
            : new { model = _model, temperature = temperatura, messages = mensajes };

        using var peticion = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        using var respuesta = await _http.PostAsync("chat/completions", peticion, ct);
        var contenido = await respuesta.Content.ReadAsStringAsync(ct);

        if (!respuesta.IsSuccessStatusCode)
            throw new HttpRequestException($"OpenAI respondió {(int)respuesta.StatusCode}: {contenido}");

        using var doc = JsonDocument.Parse(contenido);
        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "";
    }
}