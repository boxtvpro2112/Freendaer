using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace Freendaer.App.Services;

public sealed class ModelCatalogService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    public async Task<IReadOnlyList<string>> GetModelsAsync(
        string provider, string endpoint, string apiKey, CancellationToken cancellationToken = default)
    {
        var baseUrl = endpoint.TrimEnd('/');
        using var request = new HttpRequestMessage(HttpMethod.Get, provider switch
        {
            "OpenAI" or "OpenRouter" => baseUrl + "/models",
            "Anthropic" => baseUrl + "/models?limit=100",
            "Google" => baseUrl + "/models?pageSize=100",
            _ => throw new NotSupportedException($"Desteklenmeyen sağlayıcı: {provider}")
        });

        switch (provider)
        {
            case "OpenAI":
            case "OpenRouter":
                request.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
                if (provider == "OpenRouter")
                {
                    request.Headers.TryAddWithoutValidation("HTTP-Referer", "https://github.com/boxtvpro2112/Freendaer");
                    request.Headers.TryAddWithoutValidation("X-Title", "FREENDEAR");
                }
                break;
            case "Anthropic":
                request.Headers.TryAddWithoutValidation("x-api-key", apiKey);
                request.Headers.TryAddWithoutValidation("anthropic-version", "2023-06-01");
                break;
            case "Google":
                request.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey);
                break;
        }

        using var response = await Http.SendAsync(request, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"{provider} model listesi isteği başarısız (HTTP {(int)response.StatusCode}): {ExtractError(json)}",
                null, response.StatusCode);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var names = new List<string>();

        if (!root.TryGetProperty(provider == "Google" ? "models" : "data", out var items) ||
            items.ValueKind != JsonValueKind.Array)
            return names;

        foreach (var item in items.EnumerateArray())
        {
            string? name = null;
            if (provider == "Google")
            {
                if (item.TryGetProperty("name", out var value))
                    name = value.GetString();
                if (!string.IsNullOrWhiteSpace(name) && name.StartsWith("models/", StringComparison.Ordinal))
                    name = name["models/".Length..];
            }
            else if (item.TryGetProperty("id", out var value))
            {
                name = value.GetString();
            }

            if (!string.IsNullOrWhiteSpace(name) && !names.Contains(name, StringComparer.OrdinalIgnoreCase))
                names.Add(name);
        }

        return names.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static string ExtractError(string body)
    {
        var detail = body;
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.TryGetProperty("error", out var error))
            {
                if (error.ValueKind == JsonValueKind.Object &&
                    error.TryGetProperty("message", out var message))
                    detail = message.GetString() ?? body;
                else if (error.ValueKind == JsonValueKind.String)
                    detail = error.GetString() ?? body;
            }
        }
        catch (JsonException) { }

        return detail.Length > 600 ? detail[..600] + "…" : detail;
    }
}