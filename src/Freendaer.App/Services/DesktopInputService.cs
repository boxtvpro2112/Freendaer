using System.Runtime.InteropServices;


namespace Freendaer.App.Services;

public sealed class DesktopInputService
{
    private const uint InputMouse = 0, InputKeyboard = 1, MouseLeftDown = 0x0002, MouseLeftUp = 0x0004, KeyUp = 0x0002, KeyUnicode = 0x0004;
    [StructLayout(LayoutKind.Sequential)] private struct INPUT { public uint type; public InputUnion data; }
    [StructLayout(LayoutKind.Explicit)] private struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mouse; [FieldOffset(0)] public KEYBDINPUT keyboard; }
    [StructLayout(LayoutKind.Sequential)] private struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public nint dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] private struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public nint dwExtraInfo; }
    private static volatile bool _emergencyStopped;
    public static bool IsEmergencyStopped => _emergencyStopped;
    public static void EmergencyStop() => _emergencyStopped = true;
    public static void ResumeAfterConfirmation() => _emergencyStopped = false;

    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, INPUT[] inputs, int size);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);

    public void Click(int x, int y, bool confirmed)
    {
        EnsureRunning();
        if (!confirmed) throw new UnauthorizedAccessException("Fare tıklaması için kullanıcı onayı gerekli.");
        var width = GetSystemMetrics(0); var height = GetSystemMetrics(1);
        if (x < 0 || y < 0 || x >= width || y >= height) throw new ArgumentOutOfRangeException(nameof(x), "Koordinatlar ekran sınırlarının dışında.");
        if (!SetCursorPos(x, y)) throw new InvalidOperationException("Fare konumu değiştirilemedi.");
        Send([Mouse(MouseLeftDown), Mouse(MouseLeftUp)]);
    }
    public void TypeText(string value, bool confirmed)
    {
        EnsureRunning();
        if (!confirmed) throw new UnauthorizedAccessException("Klavye girişi için kullanıcı onayı gerekli.");
        if (string.IsNullOrEmpty(value)) return;
        if (value.Length > 2000) throw new ArgumentException("Tek seferde en fazla 2000 karakter yazılabilir.");
        foreach (var ch in value) { EnsureRunning(); Send([Keyboard(ch, KeyUnicode), Keyboard(ch, KeyUnicode | KeyUp)]); }
    }
    private static void EnsureRunning() { if (_emergencyStopped) throw new OperationCanceledException("Acil durdurma etkin. Önce kontrolü yeniden etkinleştir."); }
    private static INPUT Mouse(uint flags) => new() { type = InputMouse, data = new InputUnion { mouse = new MOUSEINPUT { dwFlags = flags } } };
    private static INPUT Keyboard(char ch, uint flags) => new() { type = InputKeyboard, data = new InputUnion { keyboard = new KEYBDINPUT { wScan = ch, dwFlags = flags } } };
    private static void Send(INPUT[] inputs) { if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>()) != inputs.Length) throw new InvalidOperationException("Windows giriş işlemini tamamlayamadı."); }
}
