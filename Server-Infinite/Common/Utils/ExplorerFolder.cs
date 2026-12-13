using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ServerInfinite.Common.Utils;

internal static class ExplorerFolder
{
    private const int Restore = 9;
    private const uint NoMoveOrResize = 0x0001 | 0x0002;
    private const uint NoActivate = 0x0010;
    private const uint AsyncWindowPosition = 0x4000;
    private static readonly nint Topmost = -1;
    private static readonly nint NotTopmost = -2;

    public static async Task OpenAsync(string folder, CancellationToken token)
    {
        // Explorer delegates to the existing shell. The launcher PID does not identify the folder window.
        using var launcher = Process.Start(new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
            ArgumentList = { folder },
            UseShellExecute = false
        });

        var previous = GetForegroundWindow();
        for (var attempt = 0; attempt < 25; attempt++)
        {
            await Task.Delay(100, token);
            var hwnd = FindWindow(folder);
            if (hwnd == 0 || !IsWindowVisible(hwnd)) continue;

            if (IsIconic(hwnd))
            {
                ShowWindowAsync(hwnd, Restore);
                continue;
            }
            if (GetForegroundWindow() == hwnd) return;
            SetForegroundWindow(hwnd);
            await Task.Delay(120, token);
            if (GetForegroundWindow() == previous && previous != hwnd && !SetForegroundWindow(hwnd))
            {
                // Windows may refuse keyboard focus to a background server. Raise only the
                // requested folder, then immediately return it to the normal window band.
                const uint flags = NoMoveOrResize | NoActivate | AsyncWindowPosition;
                if (SetWindowPos(hwnd, Topmost, 0, 0, 0, 0, flags))
                    SetWindowPos(hwnd, NotTopmost, 0, 0, 0, 0, flags);
            }
            return;
        }
    }

    private static nint FindWindow(string folder)
    {
        var shellType = Type.GetTypeFromProgID("Shell.Application");
        if (shellType is null) return 0;
        object? shell = null, windows = null;
        try
        {
            shell = Activator.CreateInstance(shellType)!;
            windows = ((dynamic)shell).Windows();
            int count = ((dynamic)windows).Count;
            for (var i = 0; i < count; i++)
            {
                object? window = null;
                try
                {
                    window = ((dynamic)windows).Item(i);
                    if (window is null) continue;
                    string url = ((dynamic)window).LocationURL;
                    if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.IsFile &&
                        string.Equals(Path.TrimEndingDirectorySeparator(uri.LocalPath), folder, StringComparison.OrdinalIgnoreCase))
                        return (nint)(long)((dynamic)window).HWND;
                }
                catch (COMException) { /* A window may close during enumeration. */ }
                finally { if (window is not null) Marshal.ReleaseComObject(window); }
            }
        }
        catch (COMException) { /* The shell may still be starting. */ }
        finally
        {
            if (windows is not null) Marshal.ReleaseComObject(windows);
            if (shell is not null) Marshal.ReleaseComObject(shell);
        }
        return 0;
    }

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(nint hwnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint hwnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindowAsync(nint hwnd, int command);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint hwnd);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
}
