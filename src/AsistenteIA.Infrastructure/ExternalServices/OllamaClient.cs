using AsistenteIA.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
namespace AsistenteIA.Infrastructure.ExternalServices;

public class OllamaClient : IOllamaClient
{
    private readonly HttpClient _httpClient;
    private readonly string _modeloEmbedding;
    private readonly string _modeloChat;
    private readonly string _modeloRouter; // NUEVO
    private readonly double _temperatura;
    private readonly ILogger<OllamaClient> _logger;
    private readonly string _keepAlive;
    private readonly string? _modeloSql;

    public OllamaClient(HttpClient httpClient, IConfiguration config, ILogger<OllamaClient> logger)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(config["Ollama:BaseUrl"] ?? "http://localhost:11434");
        _httpClient.Timeout = TimeSpan.FromMinutes(5);
        _modeloEmbedding = config["Ollama:ModeloEmbedding"] ?? "nomic-embed-text";
        _modeloChat = config["Ollama:ModeloChat"] ?? "llama3.2:3b";
        _modeloRouter = config["Ollama:ModeloRouter"] ?? "llama3.2:1b"; // NUEVO
        _temperatura = config.GetValue<double?>("Ollama:Temperatura") ?? 0.3;
        _logger = logger;
        _keepAlive = config["Ollama:KeepAlive"] ?? "30m";
        _modeloSql = config["Ollama:ModeloSql"];
    }

    private static long Ms(JsonElement root, string campo) =>
    root.TryGetProperty(campo, out var v) ? v.GetInt64() / 1_000_000 : 0;

    public async Task PrecargarModelosAsync()
    {
        var modelos = new[] { _modeloChat, _modeloRouter, _modeloSql }
            .Where(m => !string.IsNullOrEmpty(m))
            .Distinct();

        foreach (var modelo in modelos)
        {
            var body = new { model = modelo, keep_alive = _keepAlive };
            var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            using var respuesta = await _httpClient.PostAsync("/api/chat", content);
            respuesta.EnsureSuccessStatusCode();
        }

        await GenerarEmbeddingAsync("precarga"); // carga el modelo de embeddings
    }

    public async Task<float[]> GenerarEmbeddingAsync(string texto)
    {
        // (sin cambios respecto a lo que ya teníamos)
        var body = new { model = _modeloEmbedding, prompt = texto, keep_alive = _keepAlive };
        var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync("/api/embeddings", content);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var embeddingArray = doc.RootElement.GetProperty("embedding");
        var resultado = new float[embeddingArray.GetArrayLength()];
        for (int i = 0; i < resultado.Length; i++)
            resultado[i] = embeddingArray[i].GetSingle();

        return resultado;
    }

    public async IAsyncEnumerable<string> GenerarRespuestaStreamAsync(
    List<MensajeChat> mensajes, string? modeloOverride = null,
    [EnumeratorCancellation] CancellationToken cancellationToken = default,
    bool formatoJson = false)
    {
        var modeloAUsar = modeloOverride ?? _modeloChat;

        var body = new Dictionary<string, object>
        {
            ["model"] = modeloAUsar,
            ["messages"] = mensajes.Select(m => new { role = m.Rol, content = m.Contenido }).ToList(),
            ["stream"] = true,
            ["options"] = new { temperature = _temperatura, num_ctx = 4096 }
        };

        if (formatoJson)
            body["format"] = "json";

        var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat") { Content = content };
        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream)
        {
            var linea = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(linea)) continue;

            using var doc = JsonDocument.Parse(linea);
            var root = doc.RootElement;

            // /api/chat devuelve el fragmento dentro de "message": { "role": "assistant", "content": "..." }
            if (root.TryGetProperty("message", out var mensaje) && mensaje.TryGetProperty("content", out var contenido))
            {
                var texto = contenido.GetString();
                if (!string.IsNullOrEmpty(texto))
                    yield return texto;
            }

            if (root.TryGetProperty("done", out var done) && done.GetBoolean())
            {
                _logger.LogInformation(
                    "Ollama [{Modelo}] carga: {Carga} ms | prompt: {PromptTokens} tokens en {PromptMs} ms | generación: {GenTokens} tokens en {GenMs} ms",
                    modeloAUsar,
                    Ms(root, "load_duration"),
                    root.TryGetProperty("prompt_eval_count", out var pc) ? pc.GetInt32() : 0,
                    Ms(root, "prompt_eval_duration"),
                    root.TryGetProperty("eval_count", out var ec) ? ec.GetInt32() : 0,
                    Ms(root, "eval_duration"));
                yield break;
            }
        }
    }

    public string ObtenerModeloRouter() => _modeloRouter; // NUEVO: helper para que RouterService lo use
}