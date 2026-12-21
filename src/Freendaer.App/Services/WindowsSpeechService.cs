using System.Globalization;
using System.Speech.Recognition;
using System.Speech.Synthesis;

namespace Freendaer.App.Services;

public sealed class WindowsSpeechService : IDisposable
{
    private readonly SpeechSynthesizer _synthesizer = new();
    private bool _disposed;

    public async Task<string> RecognizeOnceAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var recognizers = SpeechRecognitionEngine.InstalledRecognizers();
        if (recognizers.Count == 0)
            throw new InvalidOperationException(
                "Windows'ta kullanılabilir bir konuşma tanıma dili bulunamadı. Windows Ayarları > Zaman ve Dil > Dil ve Bölge bölümünden konuşma bileşenlerini yükle.");

        var selected = recognizers.FirstOrDefault(x =>
            string.Equals(x.Culture.Name, "tr-TR", StringComparison.OrdinalIgnoreCase))
            ?? recognizers.FirstOrDefault(x =>
                string.Equals(x.Culture.Name, CultureInfo.CurrentUICulture.Name, StringComparison.OrdinalIgnoreCase))
            ?? recognizers[0];

        using var engine = new SpeechRecognitionEngine(selected);
        engine.LoadGrammar(new DictationGrammar());
        engine.SetInputToDefaultAudioDevice();

        var completion = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        string? recognizedText = null;

        engine.SpeechRecognized += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Result?.Text) && e.Result.Confidence >= 0.45)
                recognizedText = e.Result.Text.Trim();
        };

        engine.RecognizeCompleted += (_, e) =>
        {
            if (e.Error is not null)
                completion.TrySetException(e.Error);
            else if (e.Cancelled)
                completion.TrySetCanceled(cancellationToken);
            else if (string.IsNullOrWhiteSpace(recognizedText))
                completion.TrySetException(new InvalidOperationException(
                    "Konuşma algılanamadı. Mikrofonunu ve Windows konuşma dilini kontrol edip tekrar dene."));
            else
                completion.TrySetResult(recognizedText);
        };

        using var registration = cancellationToken.Register(() =>
        {
            try { engine.RecognizeAsyncCancel(); }
            catch (InvalidOperationException) { }
        });

        engine.RecognizeAsync(RecognizeMode.Single);
        return await completion.Task;
    }

    public Task SpeakAsync(string text)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (string.IsNullOrWhiteSpace(text))
            return Task.CompletedTask;

        _synthesizer.SpeakAsyncCancelAll();

        var completion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        EventHandler<SpeakCompletedEventArgs>? handler = null;
        handler = (_, e) =>
        {
            if (handler is not null)
                _synthesizer.SpeakCompleted -= handler;

            if (e.Error is not null)
                completion.TrySetException(e.Error);
            else if (e.Cancelled)
                completion.TrySetCanceled();
            else
                completion.TrySetResult();
        };

        _synthesizer.SpeakCompleted += handler;

        try
        {
            var turkishVoice = _synthesizer.GetInstalledVoices()
                .FirstOrDefault(x => x.Enabled &&
                    string.Equals(x.VoiceInfo.Culture.Name, "tr-TR", StringComparison.OrdinalIgnoreCase));
            if (turkishVoice is not null)
                _synthesizer.SelectVoice(turkishVoice.VoiceInfo.Name);

            _synthesizer.SpeakAsync(text);
        }
        catch
        {
            _synthesizer.SpeakCompleted -= handler;
            throw;
        }

        return completion.Task;
    }

    public void StopSpeaking()
    {
        if (!_disposed)
            _synthesizer.SpeakAsyncCancelAll();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _synthesizer.SpeakAsyncCancelAll();
        _synthesizer.Dispose();
    }
}
