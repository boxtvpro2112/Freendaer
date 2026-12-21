using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Freendaer.App.Services;

namespace Freendaer.App;

public partial class HistoryWindow : Window
{
    private readonly ChatHistoryService _history = new();
    private List<StoredChatSession> _sessions = [];

    public StoredChatSession? SelectedSession { get; private set; }

    public HistoryWindow()
    {
        InitializeComponent();
        LoadHistory();
    }

    private void LoadHistory()
    {
        try
        {
            _sessions = _history.LoadAll()
                .OrderByDescending(session => session.UpdatedAt)
                .ToList();
            HistoryList.ItemsSource = _sessions;
            StatusText.Text = _sessions.Count == 0
                ? "Henüz kayıtlı sohbet yok."
                : $"{_sessions.Count} kayıtlı sohbet";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Sohbet geçmişi okunamadı.";
            MessageBox.Show($"Sohbet geçmişi açılamadı: {ex.Message}",
                "FREENDAER", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private StoredChatSession? GetSelectedSession() =>
        HistoryList.SelectedItem as StoredChatSession;

    private void HistoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var session = GetSelectedSession();
        if (session is null)
        {
            DetailsTitle.Text = "Bir sohbet seç";
            DetailsMeta.Text = "Seçtiğin konuşmayı buradan açabilirsin.";
            DetailsPreview.Text = string.Empty;
            return;
        }

        DetailsTitle.Text = session.Title;
        DetailsMeta.Text = $"{session.UpdatedAt:dd.MM.yyyy HH:mm} · {session.Turns.Count} mesaj";
        var firstUserMessage = session.Turns.FirstOrDefault(turn => turn.Role == "user")?.Content;
        DetailsPreview.Text = string.IsNullOrWhiteSpace(firstUserMessage)
            ? "Bu sohbette önizlenecek mesaj yok."
            : firstUserMessage.Length > 280 ? firstUserMessage[..280] + "…" : firstUserMessage;
    }

    private void HistoryList_MouseDoubleClick(object sender, MouseButtonEventArgs e) =>
        OpenSelectedSession();

    private void OpenButton_Click(object sender, RoutedEventArgs e) => OpenSelectedSession();

    private void OpenSelectedSession()
    {
        var session = GetSelectedSession();
        if (session is null)
        {
            MessageBox.Show("Önce açmak istediğin sohbeti seç.", "FREENDAER",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        SelectedSession = session;
        DialogResult = true;
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        var session = GetSelectedSession();
        if (session is null)
        {
            MessageBox.Show("Silmek için önce bir sohbet seç.", "FREENDAER",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (MessageBox.Show($"“{session.Title}” sohbetini kalıcı olarak silmek istiyor musun?",
            "Sohbeti sil", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        try
        {
            _history.Delete(session.Id);
            LoadHistory();
            DetailsTitle.Text = "Sohbet silindi";
            DetailsMeta.Text = "Seçilen sohbet geçmişten kaldırıldı.";
            DetailsPreview.Text = string.Empty;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Sohbet silinemedi: {ex.Message}", "FREENDAER",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
