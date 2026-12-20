using System.Windows;
using System.Windows.Controls;
using Freendaer.App.Services;

namespace Freendaer.App;

public partial class ProviderSettingsWindow : Window
{
    private readonly ProviderSettingsService _settings = new();

    public ProviderSettingsWindow()
    {
        InitializeComponent();
        var active = _settings.GetActiveProvider();
        ProviderCombo.SelectedIndex = ProviderCombo.Items
            .Cast<ComboBoxItem>()
            .ToList()
            .FindIndex(item => item.Tag?.ToString() == active);
        if (ProviderCombo.SelectedIndex < 0)
            var active = _settings.GetActiveProvider();
        ProviderCombo.SelectedIndex = ProviderCombo.Items.Cast<ComboBoxItem>()
            .ToList().FindIndex(item => item.Tag?.ToString() == active);
        if (ProviderCombo.SelectedIndex < 0)
            ProviderCombo.SelectedIndex = 0;
        LoadSelectedProvider();
    }

    private string SelectedProvider =>
        (ProviderCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "OpenAI";

    private void ProviderCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded)
            LoadSelectedProvider();
    }

    private void LoadSelectedProvider()
    {
        var provider = SelectedProvider;
        var config = _settings.Load(provider);
        EndpointInput.Text = config?.Endpoint ?? ProviderDefaults.Endpoint(provider);
        ModelInput.Text = config?.Model ?? string.Empty;
        ApiKeyInput.Password = string.Empty;
        StatusText.Text = config is null ? "Bu sağlayıcı için henüz ayar kaydedilmedi." : "Kayıtlı ayarlar yüklendi. Güvenlik nedeniyle anahtar tekrar gösterilmez.";
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var endpoint = EndpointInput.Text.Trim();
        var model = ModelInput.Text.Trim();
        var apiKey = ApiKeyInput.Password.Trim();

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            StatusText.Text = "Geçerli bir HTTP veya HTTPS API adresi gir.";
            return;
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            StatusText.Text = "Model kimliğini girmen gerekiyor.";
            return;
        }

        try
        {
            _settings.Save(SelectedProvider, new ProviderConfiguration(endpoint, model), apiKey);
            _settings.SetActiveProvider(SelectedProvider);
            ApiKeyInput.Clear();
            StatusText.Text = "Ayarlar kaydedildi. API anahtarı Windows DPAPI ile şifrelendi.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Kaydetme başarısız: {ex.Message}";
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
