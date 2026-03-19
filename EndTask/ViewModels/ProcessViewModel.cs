using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EndTask.Models;
using EndTask.Services.Interfaces;

namespace EndTask.ViewModels;

/// <summary>
/// Represents a single process tile displayed in the main grid.
/// Exposes hover state, the process icon/name, and the "End Process" command.
/// </summary>
public sealed partial class ProcessViewModel : ObservableObject
{
    private readonly IProcessMonitorService _monitor;
    private readonly ProcessInfo _info;

    // ── Bindable properties ─────────────────────────────────────────────────

    public int    ProcessId        => _info.ProcessId;
    public IntPtr MainWindowHandle => _info.MainWindowHandle;
    public string ProcessName      => _info.ProcessName;
    public string WindowTitle      => _info.WindowTitle;
    public string DisplayName      => _info.DisplayName;
    public string ExecutablePath   => _info.ExecutablePath;

    public BitmapSource? Icon => _info.Icon;

    /// <summary>True while the mouse cursor is over this tile.</summary>
    [ObservableProperty]
    private bool _isHovered;

    /// <summary>True while the end-process operation is in progress.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEndable))]
    private bool _isEnding;

    /// <summary>Whether the tile's close button should be interactive.</summary>
    public bool IsEndable => !IsEnding;

    // ── Tooltip text ────────────────────────────────────────────────────────

    public string Tooltip =>
        $"{ProcessName}  (PID {ProcessId})\n{WindowTitle}\n{ExecutablePath}";

    // ── Events ──────────────────────────────────────────────────────────────

    /// <summary>Raised after the process has been terminated (or a termination was requested).</summary>
    public event EventHandler<int>? ProcessEnded;

    // ── Constructor ─────────────────────────────────────────────────────────

    public ProcessViewModel(ProcessInfo info, IProcessMonitorService monitor)
    {
        _info    = info;
        _monitor = monitor;
    }

    // ── Commands ────────────────────────────────────────────────────────────

    [RelayCommand(CanExecute = nameof(IsEndable))]
    private async Task EndProcessAsync()
    {
        if (IsEnding) return;
        IsEnding = true;

        try
        {
            await _monitor.EndProcessAsync(ProcessId, MainWindowHandle).ConfigureAwait(false);
        }
        finally
        {
            // Notify the parent ViewModel to remove this tile regardless of
            // whether termination succeeded, so the UI stays responsive.
            ProcessEnded?.Invoke(this, ProcessId);
        }
    }
}
