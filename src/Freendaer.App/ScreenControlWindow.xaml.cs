using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Freendaer.App.Services;
using Freendaer.App.AI;

namespace Freendaer.App;

public partial class ScreenControlWindow : Window
{
    private readonly ScreenCaptureService _capture = new();
    private readonly DesktopInputService _input = new();
    private readonly ChatCompletionService _chat = new();

    public ScreenControlWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => CaptureScreen();
    }

    private void Capture_Click(object sender, RoutedEventArgs e) => CaptureScreen();

    private void CaptureScreen()
    {
        try
        {
            var bytes = _capture.CapturePrimaryScreenPng();
            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            ScreenImage.Source = image;
            StatusText.Text = $"Ekran görüntüsü alındı · {DateTime.Now:HH:mm:ss} · {image.PixelWidth} × {image.PixelHeight}";
        }
        catch (Exception ex) { StatusText.Text = $"Ekran görüntüsü alınamadı: {ex.Message}"; }
    }

    private void EmergencyStop_Click(object sender, RoutedEventArgs e)
    {
        DesktopInputService.EmergencyStop();
        StatusText.Text = "ACİL DURDURMA ETKİN · Fare ve klavye girişleri engellendi.";
        MessageBox.Show("Fare ve klavye kontrolü durduruldu.", "FREENDEAR · Acil durdurma", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void Resume_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Fare ve klavye kontrolünü yeniden etkinleştirmek istiyor musun?", "Kontrolü yeniden aç",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        DesktopInputService.ResumeAfterConfirmation();
        StatusText.Text = "Kontrol yeniden etkin. Her işlem yine ayrı onay ister.";
    }

    private async void Analyze_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button analyzeButton) analyzeButton.IsEnabled = false;

        try
        {
            var image = _capture.CapturePrimaryScreenPng();
            StatusText.Text = "Ekran görüntüsü AI sağlayıcısına gönderiliyor...";
            const string prompt = """
                Bu ekran görüntüsünü bir masaüstü arayüz analiz uzmanı gibi incele.
                Yalnızca görüntüde gerçekten seçebildiğin uygulama ve arayüz öğelerini belirt.
                Belirsiz metinleri veya konumları tahmin etme. Hiçbir fare/klavye işlemi yapma
                ve hiçbir işlemin yapılmış olduğunu söyleme.

                Yalnızca geçerli JSON döndür; Markdown kod bloğu veya açıklama ekleme.
                Şu şemayı kullan:
                {
                  "screen_summary": "Ekranın kısa özeti",
                  "visible_elements": [
                    { "name": "Öğe adı", "location": "Ekrandaki yaklaşık konumu", "purpose": "Ne işe yaradığı" }
                  ],
                  "suggested_actions": [
                    { "action": "Önerilen işlem", "target": "Hedef öğe", "reason": "Neden önerildiği", "risk": "low, medium veya high" }
                  ],
                  "warnings": ["Dikkat edilmesi gereken durum"]
                }

                En fazla 8 görünür öğe ve 5 işlem önerisi ver.
                Öneriler yalnızca tavsiye niteliğinde olsun. Dosya silme, ödeme, satın alma,
                mesaj/e-posta gönderme, hesap veya güvenlik ayarlarını değiştirme gibi önemli
                işlemleri otomatikleştirmeyi önerme; böyle bir ihtiyaç görünüyorsa açıkça uyar.
                """;

            var answer = await _chat.AnalyzeImageAsync(image, prompt);
            var report = FormatScreenAnalysis(answer);
            MessageBox.Show(report, "FREENDEAR · Ekran analizi ve işlem önerileri",
                MessageBoxButton.OK, MessageBoxImage.Information);
            StatusText.Text = "Ekran analiz edildi. Yalnızca öneriler gösterildi; hiçbir işlem uygulanmadı.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Analiz tamamlanamadı.";
            MessageBox.Show(ex.Message, "Ekran analizi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            if (sender is Button button) button.IsEnabled = true;
        }
    }

    private static string FormatScreenAnalysis(string response)
    {
        var start = response.IndexOf('{');
        var end = response.LastIndexOf('}');
        if (start < 0 || end <= start)
            return "AI yanıtı yapılandırılmış biçimde gelmedi. Ham yanıt:\n\n" +
                response + "\n\nNot: Bu yalnızca analizdir; hiçbir işlem uygulanmadı.";

        try
        {
            using var document = JsonDocument.Parse(response[start..(end + 1)]);
            var root = document.RootElement;
            var output = new StringBuilder();

            output.AppendLine("EKRANIN ÖZETİ");
            output.AppendLine(ReadString(root, "screen_summary", "Özet sunulmadı."));
            output.AppendLine();
            output.AppendLine("GÖRÜNEN ARAYÜZ ÖĞELERİ");

            AppendObjectArray(output, root, "visible_elements", item =>
            {
                var name = ReadString(item, "name", "Adı belirlenemedi");
                var location = ReadString(item, "location", "Konum belirtilmedi");
                var purpose = ReadString(item, "purpose", "Açıklama yok");
                return $"• {name} — {location}\n  {purpose}";
            }, "Görünür öğe tespit edilmedi.");

            output.AppendLine();
            output.AppendLine("AI İŞLEM ÖNERİLERİ");
            AppendObjectArray(output, root, "suggested_actions", item =>
            {
                var action = ReadString(item, "action", "İşlem belirtilmedi");
                var target = ReadString(item, "target", "Hedef belirtilmedi");
                var reason = ReadString(item, "reason", "Gerekçe belirtilmedi");
                var risk = ReadString(item, "risk", "Belirtilmedi").ToUpperInvariant();
                return $"• [{risk}] {action}\n  Hedef: {target}\n  Gerekçe: {reason}";
            }, "İşlem önerisi sunulmadı.");

            output.AppendLine();
            output.AppendLine("UYARILAR");
            AppendStringArray(output, root, "warnings");

            output.AppendLine();
            output.AppendLine("GÜVENLİK: Bunlar yalnızca AI önerileridir. Hiçbir fare veya klavye işlemi uygulanmadı.");
            return output.ToString();
        }
        catch (JsonException)
        {
            return "AI yanıtı okunabilir JSON biçiminde değildi. Ham yanıt:\n\n" +
                response + "\n\nNot: Hiçbir işlem uygulanmadı.";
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

    private static void AppendObjectArray(
        StringBuilder output, JsonElement root, string property,
        Func<JsonElement, string> formatter, string emptyMessage)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty(property, out var array) ||
            array.ValueKind != JsonValueKind.Array ||
            array.GetArrayLength() == 0)
        {
            output.AppendLine(emptyMessage);
            return;
        }

        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Object)
                output.AppendLine(formatter(item));
        }
    }

    private static void AppendStringArray(StringBuilder output, JsonElement root, string property)
    {
        if (root.ValueKind == JsonValueKind.Object &&
            root.TryGetProperty(property, out var array) &&
            array.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in array.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                    output.AppendLine("• " + item.GetString());
            }
        }
    }

    private sealed record PlannedAction(string ActionType, string Target, string Reason, int X, int Y, string Text, string Shortcut);

    private async void PlanTask_Click(object sender, RoutedEventArgs e)
    {
        var request = TaskRequestInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(request))
        {
            MessageBox.Show("Önce masaüstünde yapılmasını istediğin işi yaz.", "Görev isteği",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (sender is Button planButton) planButton.IsEnabled = false;
        try
        {
            var screenshot = _capture.CapturePrimaryScreenPng();
            StatusText.Text = "AI görev planını hazırlıyor...";
            var prompt = """
                Sen FREENDEAR masaüstü asistanının güvenli görev planlayıcısısın.
                Ekran görüntüsünü incele ve kullanıcının isteği için en fazla 5 küçük adımlı bir plan hazırla.
                Yalnızca şu eylem türlerine izin ver:
                - click: Görüntüde kesin olarak görülen hedefe sol tıklama. x ve y, ekran görüntüsünün
                  sol üst köşesinden itibaren piksel koordinatları olmalı. Emin değilsen adım üretme.
                - type_text: Yalnızca kullanıcının isteğinde açıkça verdiği, hassas olmayan metni odaktaki
                  alana yazma. Metni uydurma; parola, doğrulama kodu veya gizli bilgi yazma.
                - shortcut: Yalnızca CTRL+C, CTRL+V, CTRL+X, CTRL+Z, CTRL+Y, CTRL+A, CTRL+S,
                  CTRL+F, ALT+TAB veya WIN+D kısayollarından biri.
                Dosya silme, ödeme, satın alma, sipariş, mesaj/e-posta gönderme, paylaşım, hesap/güvenlik
                ayarı değiştirme, parola/kimlik bilgisi girme veya geri alınması zor işlemler için adım üretme.
                Böyle bir istek varsa steps dizisini boş bırak ve task_summary içinde nedenini açıkla.
                Görünmeyen öğe, koordinat veya pencere uydurma. Hiçbir işlemi uygulama; yalnızca plan üret.
                Yalnızca geçerli JSON döndür, Markdown kullanma:
                {
                  "task_summary": "Planın kısa açıklaması",
                  "steps": [
                    {
                      "action_type": "click | type_text | shortcut",
                      "target": "Hedef öğe",
                      "reason": "Bu adımın amacı",
                      "x": 0,
                      "y": 0,
                      "text": "",
                      "shortcut": ""
                    }
                  ]
                }
                click dışında kullanılmayan alanları boş bırak veya 0 yaz.
                """;
            prompt += "\n\nKULLANICININ GÖREVİ:\n" + request;

            var response = await _chat.AnalyzeImageAsync(screenshot, prompt);
            var (summary, steps) = ParseTaskPlan(response, request);
            if (steps.Count == 0)
            {
                MessageBox.Show(summary + "\n\nAI güvenli ve uygulanabilir bir adım oluşturmadı.",
                    "FREENDEAR · Görev planı", MessageBoxButton.OK, MessageBoxImage.Information);
                StatusText.Text = "Görev planlandı; uygulanabilir güvenli adım bulunamadı.";
                return;
            }

            var overview = new StringBuilder();
            overview.AppendLine(summary);
            overview.AppendLine();
            overview.AppendLine("Hazırlanan adımlar:");
            for (var i = 0; i < steps.Count; i++)
                overview.AppendLine($"{i + 1}. {DescribeAction(steps[i])}");

            if (MessageBox.Show(overview.ToString() + "\n\nAdımlar sırayla gösterilecek ve her biri için ayrıca onay istenecek. İlk adıma geçilsin mi?",
                "FREENDEAR · Görev planını incele", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                StatusText.Text = "Görev planı kullanıcı tarafından iptal edildi.";
                return;
            }

            var completed = 0;
            foreach (var step in steps)
            {
                if (DesktopInputService.IsEmergencyStopped)
                    throw new OperationCanceledException("Acil durdurma etkin.");

                var confirmation = $"İşlem: {DescribeAction(step)}\n\nGerekçe: {step.Reason}\n\nBu adım uygulansın mı?";
                if (MessageBox.Show(confirmation, "FREENDEAR · Adım onayı",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                {
                    StatusText.Text = $"Kullanıcı işlemi durdurdu. Tamamlanan adım: {completed}/{steps.Count}.";
                    return;
                }

                switch (step.ActionType)
                {
                    case "click": _input.Click(step.X, step.Y, true); break;
                    case "type_text": _input.TypeText(step.Text, true); break;
                    case "shortcut": _input.PressShortcut(step.Shortcut, true); break;
                    default: throw new InvalidOperationException("Desteklenmeyen eylem türü engellendi.");
                }
                completed++;
                StatusText.Text = $"Onaylanan adım uygulandı · {completed}/{steps.Count}";
            }

            MessageBox.Show($"Onaylanan {completed} adım tamamlandı.", "FREENDEAR · Görev tamamlandı",
                MessageBoxButton.OK, MessageBoxImage.Information);
            CaptureScreen();
        }
        catch (Exception ex)
        {
            StatusText.Text = "Görev planı tamamlanamadı veya durduruldu.";
            MessageBox.Show(ex.Message, "FREENDEAR · Görev yürütme", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            if (sender is Button button) button.IsEnabled = true;
        }
    }

    private static (string Summary, List<PlannedAction> Steps) ParseTaskPlan(string response, string userRequest)
    {
        var start = response.IndexOf('{');
        var end = response.LastIndexOf('}');
        if (start < 0 || end <= start)
            throw new InvalidOperationException("AI geçerli bir JSON görev planı döndürmedi.");

        using var document = JsonDocument.Parse(response[start..(end + 1)]);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException("Görev planının biçimi geçersiz.");

        var summary = ReadString(root, "task_summary", "Görev özeti sunulmadı.");
        var steps = new List<PlannedAction>();
        if (!root.TryGetProperty("steps", out var array) || array.ValueKind != JsonValueKind.Array)
            return (summary, steps);

        foreach (var item in array.EnumerateArray().Take(5))
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var type = ReadString(item, "action_type", "").Trim().ToLowerInvariant();
            var target = ReadString(item, "target", "Hedef belirtilmedi");
            var reason = ReadString(item, "reason", "Gerekçe belirtilmedi");
            var x = item.TryGetProperty("x", out var xv) && xv.TryGetInt32(out var px) ? px : -1;
            var y = item.TryGetProperty("y", out var yv) && yv.TryGetInt32(out var py) ? py : -1;
            var text = ReadString(item, "text", "");
            var shortcut = ReadString(item, "shortcut", "").Trim().ToUpperInvariant();

            // AI çıktısı güvenilir kabul edilmez: tüm eylemler uygulama tarafında doğrulanır.
            target = target.Length > 160 ? target[..160] : target;
            reason = reason.Length > 240 ? reason[..240] : reason;

            var valid = type switch
            {
                "click" => DesktopInputService.IsPointOnPrimaryScreen(x, y),
                // AI yalnızca kullanıcının isteğinde birebir bulunan metni yazabilir.
                "type_text" => !string.IsNullOrWhiteSpace(text) &&
                    text.Length <= 2000 &&
                    userRequest.Contains(text, StringComparison.Ordinal),
                "shortcut" => new[] { "CTRL+C", "CTRL+V", "CTRL+X", "CTRL+Z", "CTRL+Y", "CTRL+A",
                    "CTRL+S", "CTRL+F", "ALT+TAB", "WIN+D" }.Contains(shortcut),
                _ => false
            };
            if (valid) steps.Add(new PlannedAction(type, target, reason, x, y, text, shortcut));
        }
        return (summary, steps);
    }

    private static string DescribeAction(PlannedAction step) => step.ActionType switch
    {
        "click" => $"Ekrana ({step.X}, {step.Y}) koordinatında tıkla · {step.Target}",
        "type_text" => $"Odaktaki alana şu metni yaz: \"{step.Text}\"",
        "shortcut" => $"Klavye kısayolunu gönder: {step.Shortcut}",
        _ => "Bilinmeyen işlem"
    };

    private void ClickAt_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(MouseX.Text, out var x) || !int.TryParse(MouseY.Text, out var y))
        {
            MessageBox.Show("X ve Y alanlarına geçerli tam sayılar gir.", "Koordinat hatası", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (MessageBox.Show($"Ekranda ({x}, {y}) koordinatına sol tıklama yapılsın mı?", "Fare işlemi onayı",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try { _input.Click(x, y, true); StatusText.Text = $"Tıklama gönderildi · ({x}, {y})"; }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Fare işlemi başarısız", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void TypeText_Click(object sender, RoutedEventArgs e)
    {
        var value = TextToType.Text;
        if (string.IsNullOrEmpty(value)) return;
        if (MessageBox.Show($"Aşağıdaki metin aktif pencereye yazılacak:\n\n{value}\n\nDevam edilsin mi?", "Klavye işlemi onayı",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try { _input.TypeText(value, true); StatusText.Text = "Klavye girişi gönderildi."; }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Klavye işlemi başarısız", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void Shortcut_Click(object sender, RoutedEventArgs e)
    {
        if (ShortcutCombo.SelectedItem is not ComboBoxItem item || item.Tag is not string shortcut) return;
        if (MessageBox.Show($"'{item.Content}' kısayolu aktif pencereye gönderilecek. Devam edilsin mi?",
            "Klavye kısayolu onayı", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            _input.PressShortcut(shortcut, true);
            StatusText.Text = $"Kısayol gönderildi · {item.Content}";
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Kısayol başarısız", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}