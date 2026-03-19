using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EndTask.Services.Interfaces;

namespace EndTask.ViewModels;

/// <summary>
/// Root ViewModel for the application window.
/// Manages the collection of <see cref="ProcessViewModel"/> tiles and
/// drives the auto-refresh timer.
/// </summary>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly IProcessMonitorService _monitor;
    private readonly IIconExtractorService  _iconExtractor;
    private readonly DispatcherTimer        _refreshTimer;
    private          bool                   _disposed;

    // ── Auto-refresh interval options (seconds) ─────────────────────────────
    public static IReadOnlyList<int> RefreshIntervals { get; } = [3, 5, 10, 15, 30];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FilteredProcesses))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private int _selectedRefreshInterval = 5;

    partial void OnSelectedRefreshIntervalChanged(int value)
        => _refreshTimer.Interval = TimeSpan.FromSeconds(value);

    [ObservableProperty]
    private bool _autoRefresh = true;

    partial void OnAutoRefreshChanged(bool value)
    {
        if (value) _refreshTimer.Start();
        else       _refreshTimer.Stop();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FilteredProcesses))]
    private ObservableCollection<ProcessViewModel> _processes = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _isRefreshing;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private bool _showSystemProcesses = false;

    partial void OnShowSystemProcessesChanged(bool value) => _ = RefreshAsync();

    // ── Filtered view ───────────────────────────────────────────────────────

    /// <summary>
    /// Processes filtered by the current search query.
    /// Returns a new list each time so the ItemsControl re-evaluates correctly.
    /// </summary>
    public List<ProcessViewModel> FilteredProcesses
    {
        get
        {
            if (string.IsNullOrWhiteSpace(SearchText))
                return [.. Processes];

            string q = SearchText.Trim();
            return Processes
                .Where(p =>
                    p.DisplayName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    p.ProcessName.Contains(q, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }

    /// <summary>True when the filtered list has no items (drives empty-state panel).</summary>
    public bool IsEmpty => FilteredProcesses.Count == 0 && !IsRefreshing;

    // ── Constructor ─────────────────────────────────────────────────────────

    public MainViewModel(IProcessMonitorService monitor, IIconExtractorService iconExtractor)
    {
        _monitor       = monitor;
        _iconExtractor = iconExtractor;

        _refreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(SelectedRefreshInterval)
        };
        _refreshTimer.Tick += async (_, _) => await RefreshAsync().ConfigureAwait(false);
        _refreshTimer.Start();
    }

    // ── Commands ────────────────────────────────────────────────────────────

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync()
    {
        if (IsRefreshing) return;
        IsRefreshing = true;
        RefreshCommand.NotifyCanExecuteChanged();

        try
        {
            // Run the heavy enumeration on a thread-pool thread to keep the UI smooth.
            var snapshot = await Task.Run(_monitor.GetGuiProcesses).ConfigureAwait(true);

            // Reconcile the live collection with the new snapshot:
            //  • Remove stale tiles whose PID+HWND no longer exist.
            //  • Add brand-new tiles for newly discovered windows.
            // This preserves hover / animation state for stable tiles.

            var existingKeys = Processes
                .ToDictionary(p => (p.ProcessId, p.MainWindowHandle));

            var snapshotKeys = snapshot
                .ToDictionary(i => (i.ProcessId, i.MainWindowHandle));

            // Remove stale.
            var toRemove = Processes
                .Where(p => !snapshotKeys.ContainsKey((p.ProcessId, p.MainWindowHandle)))
                .ToList();
            foreach (var vm in toRemove)
                Processes.Remove(vm);

            // Add new.
            foreach (var info in snapshot)
            {
                var key = (info.ProcessId, info.MainWindowHandle);
                if (!existingKeys.ContainsKey(key))
                {
                    var vm = new ProcessViewModel(info, _monitor);
                    vm.ProcessEnded += OnProcessEnded;
                    Processes.Add(vm);
                }
            }

            OnPropertyChanged(nameof(FilteredProcesses));
            OnPropertyChanged(nameof(IsEmpty));

            int total = Processes.Count;
            StatusMessage = $"{total} process{(total == 1 ? "" : "es")} — last updated {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Refresh failed: {ex.Message}";
        }
        finally
        {
            IsRefreshing = false;
            RefreshCommand.NotifyCanExecuteChanged();
        }
    }

    private bool CanRefresh() => !IsRefreshing;

    private void OnProcessEnded(object? sender, int pid)
    {
        if (sender is ProcessViewModel vm)
        {
            vm.ProcessEnded -= OnProcessEnded;
            Processes.Remove(vm);
            OnPropertyChanged(nameof(FilteredProcesses));
            OnPropertyChanged(nameof(IsEmpty));
        }

        // Schedule a full refresh shortly after to sync with the OS.
        Task.Delay(800).ContinueWith(_ =>
        {
            System.Windows.Application.Current?.Dispatcher.Invoke(
                async () => await RefreshAsync().ConfigureAwait(false));
        });
    }

    // ── Initialise (called once from the view) ──────────────────────────────

    public async Task InitialiseAsync() => await RefreshAsync().ConfigureAwait(false);

    // ── IDisposable ─────────────────────────────────────────────────────────

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _refreshTimer.Stop();
    }
}
