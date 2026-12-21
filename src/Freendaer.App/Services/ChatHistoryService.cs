using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Freendaer.App.AI;

namespace Freendaer.App.Services;

public sealed record StoredChatSession(
    string Id,
    string Title,
    DateTime UpdatedAt,
    List<ChatTurn> Turns);

public sealed class ChatHistoryService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FREENDAER");
    private string HistoryPath => Path.Combine(_root, "chat-history.bin");

    public List<StoredChatSession> LoadAll()
    {
        if (!File.Exists(HistoryPath))
            return [];

        var encrypted = File.ReadAllBytes(HistoryPath);
        var clear = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
        try
        {
            return JsonSerializer.Deserialize<List<StoredChatSession>>(clear) ?? [];
        }
        finally
        {
            CryptographicOperations.ZeroMemory(clear);
        }
    }

    public void Save(StoredChatSession session)
    {
        if (session.Turns.Count == 0)
            return;

        var sessions = LoadAll();
        var existingIndex = sessions.FindIndex(item => item.Id == session.Id);
        if (existingIndex >= 0)
            sessions[existingIndex] = session;
        else
            sessions.Add(session);

        sessions = sessions
            .OrderByDescending(item => item.UpdatedAt)
            .Take(100)
            .ToList();

        WriteAll(sessions);
    }

    public void Delete(string sessionId)
    {
        var sessions = LoadAll();
        sessions.RemoveAll(item => item.Id == sessionId);
        WriteAll(sessions);
    }

    private void WriteAll(List<StoredChatSession> sessions)
    {
        Directory.CreateDirectory(_root);

        var clear = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(sessions, JsonOptions));
        byte[] encrypted;
        try
        {
            encrypted = ProtectedData.Protect(clear, null, DataProtectionScope.CurrentUser);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(clear);
        }

        var temporaryPath = HistoryPath + ".tmp";
        try
        {
            File.WriteAllBytes(temporaryPath, encrypted);
            File.Move(temporaryPath, HistoryPath, true);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(encrypted);
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }
}
