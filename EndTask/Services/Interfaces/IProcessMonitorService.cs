using EndTask.Models;

namespace EndTask.Services.Interfaces;

/// <summary>
/// Discovers all currently visible GUI processes on the desktop.
/// </summary>
public interface IProcessMonitorService
{
    /// <summary>
    /// Returns a snapshot of every top-level, visible window mapped to its
    /// owning process, with icons pre-fetched.
    /// </summary>
    IReadOnlyList<ProcessInfo> GetGuiProcesses();

    /// <summary>
    /// Terminates the process identified by <paramref name="processId"/>.
    /// First attempts a graceful <c>WM_CLOSE</c>; force-kills after the
    /// given timeout if the window does not disappear.
    /// </summary>
    Task EndProcessAsync(int processId, IntPtr mainWindowHandle,
                         TimeSpan gracePeriod = default);
}
