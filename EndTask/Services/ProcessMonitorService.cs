using System.Diagnostics;
using System.Text;
using EndTask.Helpers;
using EndTask.Models;
using EndTask.Services.Interfaces;

namespace EndTask.Services;

/// <summary>
/// Discovers all visible GUI processes by walking the top-level window list.
/// Each visible, non-tool window that belongs to a real process yields one
/// <see cref="ProcessInfo"/> entry — so two windows of the same app produce
/// two separate tiles, matching Task-Manager behaviour.
/// </summary>
public sealed class ProcessMonitorService : IProcessMonitorService
{
    private readonly IIconExtractorService _iconExtractor;

    // Processes whose names we always hide from the tile view.
    private static readonly HashSet<string> _systemProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "explorer",        // desktop shell
        "ApplicationFrameHost",
        "TextInputHost",
        "StartMenuExperienceHost",
        "SearchHost",
        "ShellExperienceHost",
        "LockApp",
        "LogonUI",
        "WinStore.App",
    };

    // Excluded our own process so we don't show EndTask in its own list.
    private static readonly int _selfPid = Environment.ProcessId;

    public ProcessMonitorService(IIconExtractorService iconExtractor)
        => _iconExtractor = iconExtractor;

    // ── Public API ──────────────────────────────────────────────────────────

    public IReadOnlyList<ProcessInfo> GetGuiProcesses()
    {
        var windowHandles = EnumerateVisibleAppWindows();
        var results       = new List<ProcessInfo>(windowHandles.Count);

        foreach (IntPtr hWnd in windowHandles)
        {
            var info = BuildProcessInfo(hWnd);
            if (info is not null)
                results.Add(info);
        }

        // Sort alphabetically by display name for a consistent layout.
        results.Sort((a, b) => string.Compare(a.ProcessName, b.ProcessName,
                                               StringComparison.OrdinalIgnoreCase));
        return results;
    }

    public async Task EndProcessAsync(
        int processId,
        IntPtr mainWindowHandle,
        TimeSpan gracePeriod = default)
    {
        if (gracePeriod == default)
            gracePeriod = TimeSpan.FromSeconds(5);

        // 1. Try a graceful close via WM_CLOSE.
        if (mainWindowHandle != IntPtr.Zero)
            NativeMethods.PostMessage(mainWindowHandle, NativeMethods.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);

        // 2. Wait for the process to exit on its own.
        var deadline = DateTime.UtcNow + gracePeriod;
        while (DateTime.UtcNow < deadline)
        {
            if (!IsProcessRunning(processId))
                return;
            await Task.Delay(200).ConfigureAwait(false);
        }

        // 3. Force-terminate.
        ForceKill(processId);
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private static List<IntPtr> EnumerateVisibleAppWindows()
    {
        IntPtr desktopHwnd = NativeMethods.GetDesktopWindow();
        IntPtr shellHwnd   = NativeMethods.GetShellWindow();
        var windows = new List<IntPtr>();

        NativeMethods.EnumWindows((hWnd, _) =>
        {
            if (hWnd == desktopHwnd || hWnd == shellHwnd)
                return true;

            if (!NativeMethods.IsWindowVisible(hWnd))
                return true;

            // Skip child / owned windows — only consider root-level ones.
            if (NativeMethods.GetParent(hWnd) != IntPtr.Zero)
                return true;

            // Skip windows owned by another window.
            if (NativeMethods.GetWindow(hWnd, NativeMethods.GW_OWNER) != IntPtr.Zero)
                return true;

            long style   = NativeMethods.GetWindowLong(hWnd, NativeMethods.GWL_STYLE);
            long exStyle = NativeMethods.GetWindowLong(hWnd, NativeMethods.GWL_EXSTYLE);

            // Must have WS_VISIBLE.
            if ((style & NativeMethods.WS_VISIBLE) == 0)
                return true;

            // Skip tool-windows (trays, overlays, etc.) unless they have WS_EX_APPWINDOW.
            bool isToolWindow = (exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0;
            bool isAppWindow  = (exStyle & NativeMethods.WS_EX_APPWINDOW)  != 0;
            if (isToolWindow && !isAppWindow)
                return true;

            windows.Add(hWnd);
            return true;
        }, IntPtr.Zero);

        return windows;
    }

    private ProcessInfo? BuildProcessInfo(IntPtr hWnd)
    {
        NativeMethods.GetWindowThreadProcessId(hWnd, out uint pid);
        if (pid == 0 || (int)pid == _selfPid)
            return null;

        string windowTitle = GetWindowTitle(hWnd);

        // Skip windows with no title (background helper windows, etc.).
        if (string.IsNullOrWhiteSpace(windowTitle))
            return null;

        Process? proc;
        try
        {
            proc = Process.GetProcessById((int)pid);
        }
        catch
        {
            return null;
        }

        if (_systemProcessNames.Contains(proc.ProcessName))
            return null;

        string exePath = SafeGetExecutablePath(proc);
        BitmapSource? icon = string.IsNullOrEmpty(exePath)
            ? null
            : _iconExtractor.ExtractIcon(exePath, largeIcon: true);

        return new ProcessInfo
        {
            ProcessId        = (int)pid,
            MainWindowHandle = hWnd,
            WindowTitle      = windowTitle,
            ProcessName      = proc.ProcessName,
            ExecutablePath   = exePath,
            Icon             = icon,
        };
    }

    private static string GetWindowTitle(IntPtr hWnd)
    {
        int len = NativeMethods.GetWindowTextLength(hWnd);
        if (len == 0) return string.Empty;
        var sb = new StringBuilder(len + 1);
        NativeMethods.GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string SafeGetExecutablePath(Process proc)
    {
        try { return proc.MainModule?.FileName ?? string.Empty; }
        catch { return string.Empty; }
    }

    private static bool IsProcessRunning(int pid)
    {
        try
        {
            Process.GetProcessById(pid);
            return true;
        }
        catch (ArgumentException) { return false; }
        catch { return true; } // Unknown error — assume still running.
    }

    private static void ForceKill(int pid)
    {
        IntPtr hProc = NativeMethods.OpenProcess(
            NativeMethods.PROCESS_TERMINATE, false, (uint)pid);
        if (hProc == IntPtr.Zero) return;

        try  { NativeMethods.TerminateProcess(hProc, 1); }
        finally { NativeMethods.CloseHandle(hProc); }
    }
}
