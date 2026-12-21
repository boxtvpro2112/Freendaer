using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace Freendaer.App.Services;

public sealed record LaunchableApp(string Id, string Name, string Description, string Executable);

public sealed class AppLauncherService
{
    private static readonly IReadOnlyList<LaunchableApp> Catalog =
    [
        new("notepad", "Not Defteri", "Metin dosyaları ve hızlı notlar.", "notepad.exe"),
        new("calculator", "Hesap Makinesi", "Windows hesap makinesi.", "calc.exe"),
        new("paint", "Paint", "Basit görsel düzenleme.", "mspaint.exe"),
        new("explorer", "Dosya Gezgini", "Dosya ve klasörleri görüntüle.", "explorer.exe")
    ];

    private readonly string _settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FREENDAER", "tool-permissions.json");

    public IReadOnlyList<LaunchableApp> GetCatalog() => Catalog;

    public Dictionary<string, bool> LoadPermissions()
    {
        try
        {
            if (!File.Exists(_settingsPath))
                return Catalog.ToDictionary(app => app.Id, _ => false);

            var saved = JsonSerializer.Deserialize<Dictionary<string, bool>>(
                File.ReadAllText(_settingsPath)) ?? new Dictionary<string, bool>();

            // Only known application IDs are accepted from the local settings file.
            return Catalog.ToDictionary(
                app => app.Id,
                app => saved.TryGetValue(app.Id, out var enabled) && enabled);
        }
        catch
        {
            return Catalog.ToDictionary(app => app.Id, _ => false);
        }
    }

    public void SavePermissions(IReadOnlyDictionary<string, bool> permissions)
    {
        var safeSettings = Catalog.ToDictionary(
            app => app.Id,
            app => permissions.TryGetValue(app.Id, out var enabled) && enabled);

        var directory = Path.GetDirectoryName(_settingsPath)!;
        Directory.CreateDirectory(directory);
        File.WriteAllText(_settingsPath, JsonSerializer.Serialize(safeSettings,
            new JsonSerializerOptions { WriteIndented = true }));
    }

    public void Launch(string appId)
    {
        var app = Catalog.FirstOrDefault(item =>
            string.Equals(item.Id, appId, StringComparison.Ordinal));

        if (app is null)
            throw new InvalidOperationException("Bu uygulama izin verilen listede bulunmuyor.");

        var permissions = LoadPermissions();
        if (!permissions.TryGetValue(app.Id, out var allowed) || !allowed)
            throw new UnauthorizedAccessException("Bu uygulama için önce araç izni vermelisin.");

        Process.Start(new ProcessStartInfo
        {
            FileName = app.Executable,
            UseShellExecute = true
        });
    }
}
