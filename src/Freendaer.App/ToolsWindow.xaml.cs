using System.Windows;
using System.Windows.Controls;
using Freendaer.App.Services;

namespace Freendaer.App;

public partial class ToolsWindow : Window
{
    private readonly AppLauncherService _launcher = new();

    public ToolsWindow()
    {
        InitializeComponent();
        LoadPermissions();
    }

    private void LoadPermissions()
    {
        var permissions = _launcher.LoadPermissions();
        NotepadPermission.IsChecked = permissions.GetValueOrDefault("notepad");
        CalculatorPermission.IsChecked = permissions.GetValueOrDefault("calculator");
        PaintPermission.IsChecked = permissions.GetValueOrDefault("paint");
        ExplorerPermission.IsChecked = permissions.GetValueOrDefault("explorer");
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var permissions = new Dictionary<string, bool>
        {
            ["notepad"] = NotepadPermission.IsChecked == true,
            ["calculator"] = CalculatorPermission.IsChecked == true,
            ["paint"] = PaintPermission.IsChecked == true,
            ["explorer"] = ExplorerPermission.IsChecked == true
        };

        try
        {
            _launcher.SavePermissions(permissions);
            MessageBox.Show("Araç izinleri bu Windows kullanıcısı için kaydedildi.",
                "FREENDAER", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"İzinler kaydedilemedi: {ex.Message}",
                "FREENDAER", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LaunchButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string appId })
            return;

        var app = _launcher.GetCatalog().FirstOrDefault(item => item.Id == appId);
        if (app is null)
            return;

        var permissions = _launcher.LoadPermissions();
        if (!permissions.GetValueOrDefault(appId))
        {
            MessageBox.Show("Önce bu uygulama için 'İzin ver' seçeneğini işaretleyip izinleri kaydet.",
                "İzin gerekli", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var confirm = MessageBox.Show(
            $"{app.Name} uygulamasını açmama izin veriyor musun?",
            "Uygulama açma onayı", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
            return;

        try
        {
            _launcher.Launch(appId);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Uygulama açılamadı: {ex.Message}",
                "FREENDAER", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ScreenControl_Click(object sender, RoutedEventArgs e) => new ScreenControlWindow { Owner = this }.ShowDialog();

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
