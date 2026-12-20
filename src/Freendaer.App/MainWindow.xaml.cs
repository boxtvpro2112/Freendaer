using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Freendaer.App.AI;
using Freendaer.App.Services;

namespace Freendaer.App;

public partial class MainWindow : Window
{
    private readonly ProviderSettingsService _providerSettings = new();
    private readonly ChatCompletionService _chatService = new();
    private readonly List<ChatTurn> _conversation = [];
    private bool _isSending;

    public MainWindow()
    {
        InitializeComponent();
        RefreshProviderStatus();
    }

    private void SetPage(string title, string subtitle)
    {
        PageTitle.Text = title;
        PageSubtitle.Text = subtitle;
    }

    private void RefreshProviderStatus()
    {
        var provider = _providerSettings.GetActiveProvider();
        var config = _providerSettings.Load(provider);
        var hasKey = false;
        try { hasKey = !string.IsNullOrWhiteSpace(_providerSettings.ReadApiKey(provider)); }
        catch { /* Invalid encrypted key is treated as missing. */ }

        if (config is not null && hasKey && !string.IsNullOrWhiteSpace(config.Model))
        {
            ProviderStatusText.Text = $"  {provider} hazır";
            SidebarProviderText.Text = $"{provider} · {config.Model}";
            SystemStatusText.Text = "  Yapılandırıldı";
            FooterStatus.Text = $"Aktif sağlayıcı: {provider} / {config.Model}";
        }
        else
        {
            ProviderStatusText.Text = "  AI bağlantısı yapılandırılmadı";
            SidebarProviderText.Text = "AI sağlayıcısı ve API anahtarı ekle.";
            SystemStatusText.Text = "  Kurulum gerekiyor";
            FooterStatus.Text = "Mesaj göndermek için AI sağlayıcı ayarlarını tamamla.";
        }
    }

    private void HomeNav_Click(object sender, RoutedEventArgs e)
    {
        _conversation.Clear();
        ConversationPanel.Children.Clear();
        AddWelcomeContent();
        SetPage("Yeni sohbet", "FREENDAER masaüstü asistanı");
        FooterStatus.Text = "Yeni sohbet hazır.";
    }

    private void AddWelcomeContent()
    {
        ConversationPanel.Children.Add(new TextBlock {
            Text = "Bilgisayarın, senin kontrolünde.", FontSize = 28, FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("TextBrush"), HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 70, 0, 0)
        });
        ConversationPanel.Children.Add(new TextBlock {
            Text = "FREENDAER ile düşün, keşfet ve işlerini kolaylaştır.", FontSize = 13,
            Foreground = (Brush)FindResource("MutedBrush"), HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 12, 0, 0)
        });
        ConversationPanel.Children.Add(new TextBlock {
            Text = "Mesajlaşmaya başlamak için bir AI sağlayıcısı bağla.", FontSize = 11,
            Foreground = (Brush)FindResource("AccentBrush"), HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 9, 0, 0)
        });
    }

    private void HistoryNav_Click(object sender, RoutedEventArgs e)
    {
        SetPage("Geçmiş", "Önceki sohbetlerin burada listelenecek.");
        MessageBox.Show("Kalıcı sohbet geçmişi sonraki geliştirme aşamasında eklenecek.",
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
        new ProviderSettingsWindow { Owner = this }.ShowDialog();
        RefreshProviderStatus();
    }

    private void SettingsNav_Click(object sender, RoutedEventArgs e)
    {
        SetPage("Ayarlar", "FREENDAER uygulama tercihleri");
        MessageBox.Show("Uygulama ayarları sonraki geliştirme aşamasında eklenecek.",
            "FREENDAER", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void PromptInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers != ModifierKeys.Shift)
        {
            e.Handled = true;
            _ = SendMessageAsync();
        }
    }

    private void SendButton_Click(object sender, RoutedEventArgs e) => _ = SendMessageAsync();

    private async Task SendMessageAsync()
    {
        if (_isSending) return;
        var message = PromptInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(message)) return;

        var provider = _providerSettings.GetActiveProvider();
        var config = _providerSettings.Load(provider);
        string? key;
        try { key = _providerSettings.ReadApiKey(provider); }
        catch (Exception ex) { FooterStatus.Text = $"API anahtarı okunamadı: {ex.Message}"; return; }

        if (config is null || string.IsNullOrWhiteSpace(config.Model) || string.IsNullOrWhiteSpace(key))
        {
            FooterStatus.Text = "Önce AI sağlayıcıları bölümünden modelini ve API anahtarını kaydet.";
            SetPage("AI bağlantısı gerekli", "Sohbet için önce bir sağlayıcı yapılandırmalısın.");
            return;
        }

        PromptInput.Clear();
        AppendMessage("Sen", message, true);
        var pending = _conversation.Append(new ChatTurn("user", message)).ToList();
        _isSending = true;
        SendButton.IsEnabled = false;
        PromptInput.IsEnabled = false;
        SendButton.Content = "…";
        FooterStatus.Text = $"{provider} yanıt hazırlıyor…";

        try
        {
            var answer = await _chatService.SendAsync(pending);
            if (string.IsNullOrWhiteSpace(answer)) answer = "Sağlayıcı boş bir yanıt döndürdü.";
            _conversation.Add(new ChatTurn("user", message));
            _conversation.Add(new ChatTurn("assistant", answer));
            AppendMessage(provider, answer, false);
            FooterStatus.Text = $"{provider} yanıt verdi.";
            SetPage("Sohbet", $"{provider} · {config.Model}");
        }
        catch (TaskCanceledException)
        {
            AppendMessage("FREENDAER", "İstek zaman aşımına uğradı veya iptal edildi. Tekrar deneyebilirsin.", false, true);
            FooterStatus.Text = "İstek zaman aşımına uğradı.";
        }
        catch (HttpRequestException ex)
        {
            AppendMessage("Bağlantı hatası", ex.Message, false, true);
            FooterStatus.Text = "AI sağlayıcısına bağlanılamadı.";
        }
        catch (Exception ex)
        {
            AppendMessage("FREENDAER", ex.Message, false, true);
            FooterStatus.Text = "İşlem tamamlanamadı.";
        }
        finally
        {
            _isSending = false;
            SendButton.IsEnabled = true;
            PromptInput.IsEnabled = true;
            SendButton.Content = "↑";
            PromptInput.Focus();
        }
    }

    private void AppendMessage(string author, string content, bool isUser, bool isError = false)
    {
        var text = new TextBlock {
            Text = content, TextWrapping = TextWrapping.Wrap, FontSize = 13, LineHeight = 21,
            Foreground = isError ? Brushes.MistyRose : (Brush)FindResource("TextBrush")
        };
        var heading = new TextBlock {
            Text = author, FontSize = 10, FontWeight = FontWeights.SemiBold,
            Foreground = isUser ? (Brush)FindResource("AccentBrush") : (Brush)FindResource("MutedBrush"),
            Margin = new Thickness(0, 0, 0, 7)
        };
        var stack = new StackPanel();
        stack.Children.Add(heading);
        stack.Children.Add(text);
        var bg = isError ? "#382323" : isUser ? "#263522" : "#1B241D";
        var border = isError ? "#704040" : "#354333";
        var bubble = new Border {
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bg)),
            BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(border)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(13),
            Padding = new Thickness(16, 13, 16, 13), Margin = new Thickness(0, 0, 0, 14),
            MaxWidth = 760, HorizontalAlignment = isUser ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            Child = stack
        };
        ConversationPanel.Children.Add(bubble);
        ConversationScrollViewer.ScrollToEnd();
    }
}
