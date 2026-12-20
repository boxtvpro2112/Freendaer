using System.Windows;
using System.Windows.Input;

namespace Freendaer.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void SetPage(string title, string subtitle)
    {
        PageTitle.Text = title;
        PageSubtitle.Text = subtitle;
    }

    private void HomeNav_Click(object sender, RoutedEventArgs e)
    {
        SetPage("Yeni sohbet", "FREENDAER masaüstü asistanı");
    }

    private void HistoryNav_Click(object sender, RoutedEventArgs e)
    {
        SetPage("Geçmiş", "Önceki sohbetlerin burada listelenecek.");
        MessageBox.Show("Sohbet geçmişi sonraki geliştirme adımında eklenecek.",
            "FREENDAER", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ToolsNav_Click(object sender, RoutedEventArgs e)
    {
        SetPage("Araçlar", "Masaüstü kontrol araçları");
        MessageBox.Show("Ekran, fare ve klavye araçları güvenli izin sistemiyle eklenecek.",
            "FREENDAER", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ProvidersNav_Click(object sender, RoutedEventArgs e)
    {
        SetPage("AI sağlayıcıları", "OpenAI, Claude, Gemini ve OpenRouter bağlantıları");
        MessageBox.Show("AI sağlayıcı yönetimini bir sonraki adımda kuracağız. API anahtarları güvenli yerel depoda tutulacak.",
            "FREENDAER", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void SettingsNav_Click(object sender, RoutedEventArgs e)
    {
        SetPage("Ayarlar", "FREENDAER uygulama tercihleri");
        MessageBox.Show("Uygulama ayarları sonraki geliştirme adımında eklenecek.",
            "FREENDAER", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void PromptInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers != ModifierKeys.Shift)
        {
            e.Handled = true;
            SendMessage();
        }
    }

    private void SendButton_Click(object sender, RoutedEventArgs e) => SendMessage();

    private void SendMessage()
    {
        var message = PromptInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(message))
            return;

        MessageBox.Show(
            "Henüz bir AI sağlayıcısı bağlanmadığı için mesaj gönderilmedi. Önce 'AI sağlayıcıları' bölümünden bağlantı kuracağız.",
            "AI bağlantısı gerekli", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
