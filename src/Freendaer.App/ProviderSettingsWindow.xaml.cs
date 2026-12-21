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
    private readonly ModelCatalogService _modelCatalog = new();
    private readonly List<string> _availableModels = new();
    private bool _isTesting;
    private bool _isRefreshingModels;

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
        ModelCombo.Text = config?.Model ?? string.Empty;
        _availableModels.Clear();
        ModelCombo.Items.Clear();
        ModelSearchInput.Clear();
        ApiKeyInput.Password = string.Empty;
        StatusText.Text = config is null
            ? "Bu sağlayıcı için henüz ayar kaydedilmedi."
            : "Kayıtlı ayarlar yüklendi. Güvenlik nedeniyle anahtar tekrar gösterilmez.";
    }

    private void ModelSearchInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isRefreshingModels)
            return;

        var currentText = ModelCombo.Text;
        var query = ModelSearchInput.Text.Trim();

        _isRefreshingModels = true;
        try
        {
            ModelCombo.Items.Clear();
            var filtered = string.IsNullOrWhiteSpace(query)
                ? _availableModels
                : _availableModels.Where(x => x.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

            foreach (var model in filtered)
                ModelCombo.Items.Add(model);

            ModelCombo.Text = currentText;
            if (_availableModels.Count > 0)
                StatusText.Text = $"{filtered.Count} / {_availableModels.Count} model gösteriliyor.";
        }
        finally
        {
            _isRefreshingModels = false;
        }
    }

    private bool TrySaveCurrentSettings(out string error)
    {
        error = string.Empty;
        var endpoint = EndpointInput.Text.Trim();
        var model = ModelCombo.Text.Trim();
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

    private async void ModelsButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isTesting)
            return;

        var endpoint = EndpointInput.Text.Trim();
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            StatusText.Text = "Model listesini almak için geçerli bir HTTPS API adresi gir.";
            return;
        }

        var apiKey = ApiKeyInput.Password.Trim();
        if (string.IsNullOrWhiteSpace(apiKey))
            apiKey = _settings.ReadApiKey(SelectedProvider) ?? string.Empty;

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            StatusText.Text = "Önce API anahtarını girmen gerekiyor.";
            return;
        }

        _isTesting = true;
        SetBusy(true);
        StatusText.Text = $"{SelectedProvider} model kataloğu alınıyor…";

        try
        {
            var models = await _modelCatalog.GetModelsAsync(SelectedProvider, endpoint, apiKey);
            if (models.Count == 0)
            {
                _availableModels.Clear();
                ModelCombo.Items.Clear();
                StatusText.Text = "Sağlayıcı erişilebilir ancak listelenecek model döndürmedi. Model kimliğini elle yazabilirsin.";
                return;
            }

            var previous = ModelCombo.Text;
            _availableModels.Clear();
            _availableModels.AddRange(models);
            ModelSearchInput.Clear();
            ModelCombo.Items.Clear();
            foreach (var model in _availableModels)
                ModelCombo.Items.Add(model);

            ModelCombo.Text = models.Contains(previous, StringComparer.OrdinalIgnoreCase)
                ? previous
                : models[0];

            StatusText.Text = $"{models.Count} model bulundu. Arama alanından filtreleyebilir veya kimliği elle yazabilirsin.";
        }
        catch (TaskCanceledException)
        {
            StatusText.Text = "Model listesi isteği zaman aşımına uğradı.";
        }
        catch (HttpRequestException ex)
        {
            StatusText.Text = $"Model listesi alınamadı: {ex.Message}";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Model listesi hatası: {ex.Message}";
        }
        finally
        {
            _isTesting = false;
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        ModelsButton.IsEnabled = !busy;
        TestButton.IsEnabled = !busy;
        SaveButton.IsEnabled = !busy;
        ProviderCombo.IsEnabled = !busy;
        EndpointInput.IsEnabled = !busy;
        ModelSearchInput.IsEnabled = !busy;
        ModelCombo.IsEnabled = !busy;
        ApiKeyInput.IsEnabled = !busy;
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
        SetBusy(true);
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
            SetBusy(false);
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}