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