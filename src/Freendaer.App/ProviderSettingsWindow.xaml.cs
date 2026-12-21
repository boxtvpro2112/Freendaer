using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using Freendaer.App.AI;
using Freendaer.App.Services;

namespace Freendaer.App;

public partial class ProviderSettingsWindow : Window
{
    private readonly ProviderSettingsService _settings = new();
    private readonly ChatCompletionService _chatService = new();
    private bool _isTesting;

    public ProviderSettingsWindow()
    {
        InitializeComponent();

        var activeProvider = _settings.GetActiveProvider();
        ProviderCombo.SelectedIndex = ProviderCombo.Items
            .Cast<ComboBoxItem>()
            .ToList()
            .FindIndex(item => item.Tag?.ToString() == activeProvider);

        if (ProviderCombo.SelectedIndex < 0)
            ProviderCombo.SelectedIndex = 0;

        LoadSelectedProvider();
    }

    private string SelectedProvider =>
        (ProviderCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "OpenAI";

    private void ProviderCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded && !_isTesting)
            LoadSelectedProvider();
    }

    private void LoadSelectedProvider()
    {
        var provider = SelectedProvider;
        var config = _settings.Load(provider);
        EndpointInput.Text = config?.Endpoint ?? ProviderDefaults.Endpoint(provider);
        ModelInput.Text = config?.Model ?? string.Empty;
        ApiKeyInput.Password = string.Empty;
        StatusText.Text = config is null
            ? "Bu sağlayıcı için henüz ayar kaydedilmedi."
            : "Kayıtlı ayarlar yüklendi. Güvenlik nedeniyle anahtar tekrar gösterilmez.";
    }

    private bool TrySaveCurrentSettings(out string error)
    {
        error = string.Empty;
        var endpoint = EndpointInput.Text.Trim();
        var model = ModelInput.Text.Trim();
        var apiKey = ApiKeyInput.Password.Trim();

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            error = "Güvenlik için geçerli bir HTTPS API adresi gir.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            error = "Model kimliğini girmen gerekiyor.";
            return false;
        }

        try
        {
            _settings.Save(SelectedProvider, new ProviderConfiguration(endpoint, model), apiKey);
            _settings.SetActiveProvider(SelectedProvider);
            ApiKeyInput.Clear();
            return true;
        }
        catch (Exception ex)
        {
            error = $"Kaydetme başarısız: {ex.Message}";
            return false;
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TrySaveCurrentSettings(out var error))
        {
            StatusText.Text = error;
            return;
        }

        StatusText.Text = "Ayarlar kaydedildi. API anahtarı Windows DPAPI ile şifrelendi.";
    }

    private async void TestButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isTesting)
            return;

        if (!TrySaveCurrentSettings(out var error))
        {
            StatusText.Text = error;
            return;
        }

        _isTesting = true;
        TestButton.IsEnabled = false;
        SaveButton.IsEnabled = false;
        ProviderCombo.IsEnabled = false;
        StatusText.Text = $"{SelectedProvider} bağlantısı kontrol ediliyor…";

        try
        {
            var answer = await _chatService.SendAsync(new[]
            {
                new ChatTurn("user", "Yalnızca 'Bağlantı başarılı.' yaz.")
            });

            if (string.IsNullOrWhiteSpace(answer))
                throw new InvalidOperationException("Sağlayıcı boş yanıt döndürdü.");

            StatusText.Text = $"Bağlantı başarılı! {SelectedProvider} modeli yanıt verdi.";
        }
        catch (TaskCanceledException)
        {
            StatusText.Text = "Bağlantı zaman aşımına uğradı. Endpoint ve ağ bağlantını kontrol et.";
        }
        catch (HttpRequestException ex)
        {
            StatusText.Text = $"Bağlantı başarısız: {ex.Message}";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Test başarısız: {ex.Message}";
        }
        finally
        {
            _isTesting = false;
            TestButton.IsEnabled = true;
            SaveButton.IsEnabled = true;
            ProviderCombo.IsEnabled = true;
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
