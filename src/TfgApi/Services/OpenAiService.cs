using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace TfgApi.Services;

public class OpenAiService
{
    private readonly HttpClient _http;
    private readonly string _model;
    private readonly string? _apiKey;

    public OpenAiService(HttpClient http, IConfiguration config)
    {
        _http = http;
        _model = config["OpenAI:Model"] ?? "gpt-4o-mini";
        _apiKey = config["OpenAI:ApiKey"];

        _http.BaseAddress = new Uri(config["OpenAI:BaseUrl"] ?? "https://api.openai.com/v1/");
        _http.Timeout = TimeSpan.FromSeconds(90);

        if (!string.IsNullOrWhiteSpace(_apiKey))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
    }

    // Envía unas instrucciones y un contenido, y devuelve la respuesta del modelo en formato JSON (como texto)
    public async Task<string> CompletarJsonAsync(string instrucciones, string contenido, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
            throw new InvalidOperationException("Falta la clave OpenAI:ApiKey en la configuración.");

        var body = new
        {
            model = _model,
            temperature = 0,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new { role = "system", content = instrucciones },
                new { role = "user", content = contenido }
            }
        };

        using var peticion = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        using var respuesta = await _http.PostAsync("chat/completions", peticion, ct);
        var json = await respuesta.Content.ReadAsStringAsync(ct);

        if (!respuesta.IsSuccessStatusCode)
            throw new HttpRequestException($"OpenAI respondió {(int)respuesta.StatusCode}: {json}");

        using var doc = JsonDocument.Parse(json);
        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "{}";
    }
}