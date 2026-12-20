using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Freendaer.App.Services;

public sealed record ProviderConfiguration(string Endpoint, string Model);

public static class ProviderDefaults
{
    public static string Endpoint(string provider) => provider switch
    {
        "OpenAI" => "https://api.openai.com/v1",
        "Anthropic" => "https://api.anthropic.com/v1",
        "Google" => "https://generativelanguage.googleapis.com/v1beta",
        "OpenRouter" => "https://openrouter.ai/api/v1",
        _ => string.Empty
    };
}

public sealed class ProviderSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FREENDAER");

    private string ConfigPath => Path.Combine(_root, "providers.json");
    private string ActiveProviderPath => Path.Combine(_root, "active-provider.txt");
    private string ActiveProviderPath => Path.Combine(_root, "active-provider.txt");
    private string KeyPath(string provider) => Path.Combine(_root, $"key-{provider.ToLowerInvariant()}.bin");

    public ProviderConfiguration? Load(string provider)
    {
        if (!File.Exists(ConfigPath))
            return null;

        var all = JsonSerializer.Deserialize<Dictionary<string, ProviderConfiguration>>(
            File.ReadAllText(ConfigPath));

        return all is not null && all.TryGetValue(provider, out var config) ? config : null;
    }

    public void Save(string provider, ProviderConfiguration config, string apiKey)
    {
        Directory.CreateDirectory(_root);

        var all = new Dictionary<string, ProviderConfiguration>(StringComparer.OrdinalIgnoreCase);
        if (File.Exists(ConfigPath))
        {
            var existing = JsonSerializer.Deserialize<Dictionary<string, ProviderConfiguration>>(
                File.ReadAllText(ConfigPath));
            if (existing is not null)
                all = new Dictionary<string, ProviderConfiguration>(existing, StringComparer.OrdinalIgnoreCase);
        }

        all[provider] = config;
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(all, JsonOptions));

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var clearBytes = Encoding.UTF8.GetBytes(apiKey);
            var encryptedBytes = ProtectedData.Protect(clearBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(KeyPath(provider), encryptedBytes);
            CryptographicOperations.ZeroMemory(clearBytes);
        }
    }

    public void SetActiveProvider(string provider)
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(ActiveProviderPath, provider);
    }

    public string GetActiveProvider()
    {
        if (!File.Exists(ActiveProviderPath))
            return "OpenAI";

        var provider = File.ReadAllText(ActiveProviderPath).Trim();
        return provider is "OpenAI" or "Anthropic" or "Google" or "OpenRouter"
            ? provider
            : "OpenAI";
    }

    public void SetActiveProvider(string provider)
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(ActiveProviderPath, provider);
    }

    public string GetActiveProvider()
    {
        if (!File.Exists(ActiveProviderPath))
            return "OpenAI";

        var provider = File.ReadAllText(ActiveProviderPath).Trim();
        return provider is "OpenAI" or "Anthropic" or "Google" or "OpenRouter" ? provider : "OpenAI";
    }

    public string? ReadApiKey(string provider)
    {
        var path = KeyPath(provider);
        if (!File.Exists(path))
            return null;

        var encryptedBytes = File.ReadAllBytes(path);
        var clearBytes = ProtectedData.Unprotect(encryptedBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
        try
        {
            return Encoding.UTF8.GetString(clearBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(clearBytes);
        }
    }
}
