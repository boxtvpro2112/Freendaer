using System.Text.Json;
using Freendaer.App.Services;

namespace Freendaer.App.AI;

public sealed record AiToolCall(
    string ToolName,
    string Target,
    string Reason,
    int X = -1,
    int Y = -1,
    string Text = "",
    string Shortcut = "",
    string AppId = "",
    string AppName = "");

public sealed record AiToolPlan(string Summary, IReadOnlyList<AiToolCall> Calls);

public sealed record ToolExecutionResult(
    int Step,
    string ToolName,
    string Status,
    string Message);

public sealed class ToolExecutionEngine
{
    private static readonly string[] AllowedShortcuts =
    [
        "CTRL+C", "CTRL+V", "CTRL+X", "CTRL+Z", "CTRL+Y",
        "CTRL+A", "CTRL+S", "CTRL+F", "ALT+TAB", "WIN+D"
    ];

    private static readonly string[] SensitiveMarkers =
    [
        "şifre", "parola", "password", "api key", "api anahtarı",
        "access token", "doğrulama kodu", "verification code", "otp"
    ];

    private readonly DesktopInputService _desktop = new();
    private readonly AppLauncherService _apps = new();

    public string GetToolCatalogPrompt()
    {
        var permissions = _apps.LoadPermissions();
        var enabledApps = _apps.GetCatalog()
            .Where(app => permissions.GetValueOrDefault(app.Id))
            .Select(app => $"{app.Id}: {app.Name}")
            .ToArray();

        return """
            Kullanabileceğin ortak araç kataloğu:
            1. desktop.click
               arguments: {"x": ekran_x, "y": ekran_y, "target": "görünen hedef", "reason": "gerekçe"}
               Yalnızca görüntüde kesin görülen hedefe tıkla; koordinatlar ekranın gerçek piksel koordinatlarıdır.
            2. desktop.type_text
               arguments: {"text": "kullanıcının isteğinde birebir bulunan hassas olmayan metin", "target": "hedef alan", "reason": "gerekçe"}
               Metin uydurma. Parola, doğrulama kodu, API anahtarı veya gizli bilgi yazma.
            3. desktop.shortcut
               arguments: {"shortcut": "CTRL+C | CTRL+V | CTRL+X | CTRL+Z | CTRL+Y | CTRL+A | CTRL+S | CTRL+F | ALT+TAB | WIN+D", "target": "hedef", "reason": "gerekçe"}
            4. app.launch
               arguments: {"app_id": "izinli uygulama kimliği", "reason": "gerekçe"}
               Yalnızca aşağıdaki izinli uygulamalardan birini açabilirsin.
            İzinli uygulamalar:
            """ + (enabledApps.Length == 0 ? "Şu anda izin verilmiş uygulama yok." : string.Join(Environment.NewLine, enabledApps)) + """

            Bu katalog dışındaki hiçbir araç, komut, dosya işlemi veya eylem kullanılamaz.
            """;
    }

    public AiToolPlan ParsePlan(string response, string userRequest)
    {
        var start = response.IndexOf('{');
        var end = response.LastIndexOf('}');
        if (start < 0 || end <= start)
            throw new InvalidOperationException("AI geçerli bir JSON araç planı döndürmedi.");

        using var document = JsonDocument.Parse(response[start..(end + 1)]);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException("Araç planının biçimi geçersiz.");

        var summary = Limit(ReadString(root, "task_summary", "Görev özeti sunulmadı."), 500);
        if (!root.TryGetProperty("tool_calls", out var callsElement) ||
            callsElement.ValueKind != JsonValueKind.Array)
            return new AiToolPlan(summary, []);

        var calls = new List<AiToolCall>();
        foreach (var item in callsElement.EnumerateArray().Take(5))
        {
            if (item.ValueKind != JsonValueKind.Object ||
                !item.TryGetProperty("tool", out var toolElement) ||
                toolElement.ValueKind != JsonValueKind.String ||
                !item.TryGetProperty("arguments", out var args) ||
                args.ValueKind != JsonValueKind.Object)
                continue;

            var tool = toolElement.GetString()?.Trim().ToLowerInvariant() ?? "";
            var target = Limit(ReadString(args, "target", "Hedef belirtilmedi"), 160);
            var reason = Limit(ReadString(args, "reason", "Gerekçe belirtilmedi"), 240);
            AiToolCall? call = tool switch
            {
                "desktop.click" => ParseClick(args, target, reason),
                "desktop.type_text" => ParseText(args, userRequest, target, reason),
                "desktop.shortcut" => ParseShortcut(args, target, reason),
                "app.launch" => ParseLaunch(args, target, reason),
                _ => null
            };

            if (call is not null)
                calls.Add(call);
        }

        return new AiToolPlan(summary, calls);
    }

    public async Task<IReadOnlyList<ToolExecutionResult>> ExecuteAsync(
        IReadOnlyList<AiToolCall> calls,
        Func<AiToolCall, int, Task<bool>> requestApproval,
        CancellationToken cancellationToken = default)
    {
        var results = new List<ToolExecutionResult>();

        for (var index = 0; index < calls.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (DesktopInputService.IsEmergencyStopped)
            {
                results.Add(new ToolExecutionResult(index + 1, calls[index].ToolName,
                    "stopped", "Acil durdurma etkin."));
                break;
            }

            var call = calls[index];
            if (!await requestApproval(call, index + 1))
            {
                results.Add(new ToolExecutionResult(index + 1, call.ToolName,
                    "rejected", "Kullanıcı bu adımı onaylamadı."));
                break;
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (DesktopInputService.IsEmergencyStopped)
                    throw new OperationCanceledException("Acil durdurma etkin.");

                ExecuteApproved(call);
                results.Add(new ToolExecutionResult(index + 1, call.ToolName,
                    "executed", "İşlem Windows'a gönderildi."));
            }
            catch (Exception ex)
            {
                results.Add(new ToolExecutionResult(index + 1, call.ToolName,
                    "failed", ex.Message));
                break;
            }
        }

        return results;
    }

    public static string Describe(AiToolCall call) => call.ToolName switch
    {
        "desktop.click" => $"Ekrana ({call.X}, {call.Y}) koordinatında tıkla · {call.Target}",
        "desktop.type_text" => $"Odaktaki alana şu metni yaz: \"{call.Text}\"",
        "desktop.shortcut" => $"Klavye kısayolunu gönder: {call.Shortcut}",
        "app.launch" => $"Uygulamayı aç: {call.AppName} ({call.AppId})",
        _ => "Bilinmeyen araç"
    };

    private AiToolCall? ParseClick(JsonElement args, string target, string reason)
    {
        var x = ReadInt(args, "x", -1);
        var y = ReadInt(args, "y", -1);
        return DesktopInputService.IsPointOnPrimaryScreen(x, y)
            ? new AiToolCall("desktop.click", target, reason, X: x, Y: y)
            : null;
    }

    private static AiToolCall? ParseText(JsonElement args, string request, string target, string reason)
    {
        var text = ReadString(args, "text", "");
        var sensitiveRequest = SensitiveMarkers.Any(marker =>
            request.Contains(marker, StringComparison.OrdinalIgnoreCase));

        if (string.IsNullOrWhiteSpace(text) || text.Length > 2000 || sensitiveRequest ||
            !request.Contains(text, StringComparison.Ordinal))
            return null;

        return new AiToolCall("desktop.type_text", target, reason, Text: text);
    }

    private static AiToolCall? ParseShortcut(JsonElement args, string target, string reason)
    {
        var shortcut = ReadString(args, "shortcut", "").Trim().ToUpperInvariant();
        return AllowedShortcuts.Contains(shortcut)
            ? new AiToolCall("desktop.shortcut", target, reason, Shortcut: shortcut)
            : null;
    }

    private AiToolCall? ParseLaunch(JsonElement args, string target, string reason)
    {
        var appId = ReadString(args, "app_id", "").Trim().ToLowerInvariant();
        var app = _apps.GetCatalog().FirstOrDefault(item => item.Id == appId);
        var permissions = _apps.LoadPermissions();
        if (app is null || !permissions.GetValueOrDefault(appId))
            return null;

        if (target == "Hedef belirtilmedi")
            target = app.Name;

        return new AiToolCall("app.launch", target, reason, AppId: app.Id, AppName: app.Name);
    }

    private void ExecuteApproved(AiToolCall call)
    {
        switch (call.ToolName)
        {
            case "desktop.click":
                _desktop.Click(call.X, call.Y, true);
                break;
            case "desktop.type_text":
                _desktop.TypeText(call.Text, true);
                break;
            case "desktop.shortcut":
                _desktop.PressShortcut(call.Shortcut, true);
                break;
            case "app.launch":
                _apps.Launch(call.AppId);
                break;
            default:
                throw new UnauthorizedAccessException("Kayıtlı olmayan araç çağrısı engellendi.");
        }
    }

    private static string ReadString(JsonElement element, string property, string fallback)
    {
        return element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty(property, out var value) &&
            value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? fallback
                : fallback;
    }

    private static int ReadInt(JsonElement element, string property, int fallback)
    {
        return element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty(property, out var value) &&
            value.TryGetInt32(out var number)
                ? number
                : fallback;
    }

    private static string Limit(string value, int maxLength) =>
        value.Length > maxLength ? value[..maxLength] : value;
}
