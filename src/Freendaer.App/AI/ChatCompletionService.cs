using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Freendaer.App.Services;

namespace Freendaer.App.AI;

public sealed record ChatTurn(string Role, string Content);

public sealed class ChatCompletionService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(120) };
    private readonly ProviderSettingsService _settings = new();

    public async Task<string> SendAsync(IReadOnlyList<ChatTurn> conversation, CancellationToken cancellationToken = default)
    {
        var provider = _settings.GetActiveProvider();
        var config = _settings.Load(provider) ?? throw new InvalidOperationException($"{provider} ayarları bulunamadı.");
        var key = _settings.ReadApiKey(provider);
        if (string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException($"{provider} API anahtarı kayıtlı değil.");
        if (string.IsNullOrWhiteSpace(config.Model)) throw new InvalidOperationException("Model kimliği boş.");

        return provider switch
        {
            "OpenAI" or "OpenRouter" => await SendOpenAiAsync(provider, config, key, conversation, cancellationToken),
            "Anthropic" => await SendAnthropicAsync(config, key, conversation, cancellationToken),
            "Google" => await SendGoogleAsync(config, key, conversation, cancellationToken),
            _ => throw new NotSupportedException($"Desteklenmeyen sağlayıcı: {provider}")
        };
    }


    public async Task<string> AnalyzeImageAsync(byte[] pngBytes, string prompt, CancellationToken cancellationToken = default)
    {
        var provider = _settings.GetActiveProvider();
        var config = _settings.Load(provider) ?? throw new InvalidOperationException($"{provider} ayarları bulunamadı.");
        var key = _settings.ReadApiKey(provider);
        if (string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException($"{provider} API anahtarı kayıtlı değil.");
        var base64 = Convert.ToBase64String(pngBytes);
        object body;
        string url;
        using var request = new HttpRequestMessage(HttpMethod.Post, "");
        switch (provider)
        {
            case "OpenAI":
            case "OpenRouter":
                url = config.Endpoint.TrimEnd('/') + "/chat/completions";
                body = new { model = config.Model, messages = new[] { new { role = "user", content = new object[] {
                    new { type = "text", text = prompt },
                    new { type = "image_url", image_url = new { url = "data:image/png;base64," + base64 } }
                } } } };
                request.RequestUri = new Uri(url);
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", key);
                if (provider == "OpenRouter") {
                    request.Headers.TryAddWithoutValidation("HTTP-Referer", "https://github.com/boxtvpro2112/Freendaer");
                    request.Headers.TryAddWithoutValidation("X-Title", "FREENDAER");
                }
                break;
            case "Anthropic":
                url = config.Endpoint.TrimEnd('/') + "/messages";
                body = new { model = config.Model, max_tokens = 2048, messages = new[] { new { role = "user", content = new object[] {
                    new { type = "text", text = prompt },
                    new { type = "image", source = new { type = "base64", media_type = "image/png", data = base64 } }
                } } } };
                request.RequestUri = new Uri(url);
                request.Headers.TryAddWithoutValidation("x-api-key", key);
                request.Headers.TryAddWithoutValidation("anthropic-version", "2023-06-01");
                break;
            case "Google":
                url = config.Endpoint.TrimEnd('/') + "/models/" + Uri.EscapeDataString(config.Model) + ":generateContent";
                body = new { contents = new[] { new { role = "user", parts = new object[] {
                    new { text = prompt }, new { inline_data = new { mime_type = "image/png", data = base64 } }
                } } } };
                request.RequestUri = new Uri(url);
                request.Headers.TryAddWithoutValidation("x-goog-api-key", key);
                break;
            default: throw new NotSupportedException($"Desteklenmeyen sağlayıcı: {provider}");
        }
        request.Content = JsonBody(body);
        using var response = await Http.SendAsync(request, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        EnsureSuccess(response.StatusCode, json, provider);
        using var doc = JsonDocument.Parse(json);
        if (provider is "OpenAI" or "OpenRouter")
            return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
        if (provider == "Anthropic")
            return string.Join(Environment.NewLine, doc.RootElement.GetProperty("content").EnumerateArray().Where(x => x.TryGetProperty("text", out _)).Select(x => x.GetProperty("text").GetString()));
        return string.Join(Environment.NewLine, doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts").EnumerateArray().Where(x => x.TryGetProperty("text", out _)).Select(x => x.GetProperty("text").GetString()));
    }

    private static async Task<string> SendOpenAiAsync(string provider, ProviderConfiguration config, string key,
        IReadOnlyList<ChatTurn> turns, CancellationToken ct)
    {
        var body = new {
            model = config.Model,
            messages = turns.Select(t => new { role = t.Role, content = t.Content }).ToArray()
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, config.Endpoint.TrimEnd('/') + "/chat/completions");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", key);
        if (provider == "OpenRouter") {
            request.Headers.TryAddWithoutValidation("HTTP-Referer", "https://github.com/boxtvpro2112/Freendaer");
            request.Headers.TryAddWithoutValidation("X-Title", "FREENDAER");
        }
        request.Content = JsonBody(body);
        using var response = await Http.SendAsync(request, ct);
        var json = await response.Content.ReadAsStringAsync(ct);
        EnsureSuccess(response.StatusCode, json, provider);
        using var doc = JsonDocument.Parse(json);
        var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content");
        if (content.ValueKind == JsonValueKind.String) return content.GetString() ?? "";
        if (content.ValueKind == JsonValueKind.Array)
            return string.Join(Environment.NewLine, content.EnumerateArray()
                .Where(x => x.TryGetProperty("text", out _)).Select(x => x.GetProperty("text").GetString()));
        throw new InvalidOperationException("AI yanıtı beklenen biçimde gelmedi.");
    }

    private static async Task<string> SendAnthropicAsync(ProviderConfiguration config, string key,
        IReadOnlyList<ChatTurn> turns, CancellationToken ct)
    {
        var body = new {
            model = config.Model, max_tokens = 2048,
            messages = turns.Where(t => t.Role is "user" or "assistant")
                .Select(t => new { role = t.Role, content = t.Content }).ToArray()
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, config.Endpoint.TrimEnd('/') + "/messages");
        request.Headers.TryAddWithoutValidation("x-api-key", key);
        request.Headers.TryAddWithoutValidation("anthropic-version", "2023-06-01");
        request.Content = JsonBody(body);
        using var response = await Http.SendAsync(request, ct);
        var json = await response.Content.ReadAsStringAsync(ct);
        EnsureSuccess(response.StatusCode, json, "Anthropic");
        using var doc = JsonDocument.Parse(json);
        return string.Join(Environment.NewLine, doc.RootElement.GetProperty("content").EnumerateArray()
            .Where(x => x.TryGetProperty("text", out _)).Select(x => x.GetProperty("text").GetString()));
    }

    private static async Task<string> SendGoogleAsync(ProviderConfiguration config, string key,
        IReadOnlyList<ChatTurn> turns, CancellationToken ct)
    {
        var url = config.Endpoint.TrimEnd('/') + "/models/" + Uri.EscapeDataString(config.Model) +
            ":generateContent";
        var body = new {
            contents = turns.Where(t => t.Role is "user" or "assistant").Select(t => new {
                role = t.Role == "assistant" ? "model" : "user",
                parts = new[] { new { text = t.Content } }
            }).ToArray()
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonBody(body) };
        request.Headers.TryAddWithoutValidation("x-goog-api-key", key);
        using var response = await Http.SendAsync(request, ct);
        var json = await response.Content.ReadAsStringAsync(ct);
        EnsureSuccess(response.StatusCode, json, "Google Gemini");
        using var doc = JsonDocument.Parse(json);
        return string.Join(Environment.NewLine, doc.RootElement.GetProperty("candidates")[0]
            .GetProperty("content").GetProperty("parts").EnumerateArray()
            .Where(x => x.TryGetProperty("text", out _)).Select(x => x.GetProperty("text").GetString()));
    }

    private static StringContent JsonBody<T>(T value) =>
        new(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json");

    private static void EnsureSuccess(HttpStatusCode status, string body, string provider)
    {
        if ((int)status is >= 200 and < 300) return;
        var detail = body;
        try {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var error)) {
                if (error.ValueKind == JsonValueKind.Object && error.TryGetProperty("message", out var message))
                    detail = message.GetString() ?? body;
                else if (error.ValueKind == JsonValueKind.String) detail = error.GetString() ?? body;
            }
        } catch (JsonException) { }
        if (detail.Length > 700) detail = detail[..700] + "…";
        throw new HttpRequestException($"{provider} isteği başarısız (HTTP {(int)status}): {detail}", null, status);
    }
}
