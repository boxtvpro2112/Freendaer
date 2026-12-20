using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Freendaer.App.Services;
using Freendaer.App.AI;

namespace Freendaer.App;

public partial class ScreenControlWindow : Window
{
    private readonly ScreenCaptureService _capture = new();
    private readonly DesktopInputService _input = new();
    private readonly ChatCompletionService _chat = new();
    public ScreenControlWindow() { InitializeComponent(); Loaded += (_, _) => CaptureScreen(); }
    private void Capture_Click(object sender, RoutedEventArgs e) => CaptureScreen();
    private void CaptureScreen()
    {
        try
        {
            var bytes = _capture.CapturePrimaryScreenPng();
            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage(); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.StreamSource = stream; image.EndInit(); image.Freeze();
            ScreenImage.Source = image;
            StatusText.Text = $"Ekran görüntüsü alındı · {DateTime.Now:HH:mm:ss} · {image.PixelWidth} × {image.PixelHeight}";
        }
        catch (Exception ex) { StatusText.Text = $"Ekran görüntüsü alınamadı: {ex.Message}"; }
    }
    private async void Analyze_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var image = _capture.CapturePrimaryScreenPng();
            StatusText.Text = "Ekran görüntüsü AI sağlayıcısına gönderiliyor...";
            var answer = await _chat.AnalyzeImageAsync(image, "Bu ekran görüntüsünü incele. Görünen uygulamaları, önemli arayüz öğelerini ve kullanıcının yapabileceği sonraki adımları Türkçe ve kısa biçimde açıkla. Hiçbir işlem yapma.");
            MessageBox.Show(answer, "FREENDAER · Ekran analizi", MessageBoxButton.OK, MessageBoxImage.Information);
            StatusText.Text = "Ekran AI tarafından analiz edildi.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Analiz tamamlanamadı.";
            MessageBox.Show(ex.Message, "Ekran analizi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ClickAt_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(MouseX.Text, out var x) || !int.TryParse(MouseY.Text, out var y)) { MessageBox.Show("X ve Y alanlarına geçerli tam sayılar gir.", "Koordinat hatası", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        if (MessageBox.Show($"Ekranda ({x}, {y}) koordinatına sol tıklama yapılsın mı?", "Fare işlemi onayı", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try { _input.Click(x, y, true); StatusText.Text = $"Tıklama gönderildi · ({x}, {y})"; }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Fare işlemi başarısız", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
    private void TypeText_Click(object sender, RoutedEventArgs e)
    {
        var value = TextToType.Text; if (string.IsNullOrEmpty(value)) return;
        if (MessageBox.Show($"Aşağıdaki metin aktif pencereye yazılacak:\n\n{value}\n\nDevam edilsin mi?", "Klavye işlemi onayı", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try { _input.TypeText(value, true); StatusText.Text = "Klavye girişi gönderildi."; }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Klavye işlemi başarısız", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}
