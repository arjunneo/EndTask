using System.Windows.Media.Imaging;

namespace EndTask.Models;

/// <summary>
/// Represents a single running GUI process captured by the process monitor.
/// </summary>
public sealed class ProcessInfo
{
    /// <summary>OS process identifier.</summary>
    public int ProcessId { get; init; }

    /// <summary>The main window handle for this entry.</summary>
    public IntPtr MainWindowHandle { get; init; }

    /// <summary>Human-readable window title (used as the display label).</summary>
    public string WindowTitle { get; init; } = string.Empty;

    /// <summary>Friendly process / application name (no extension).</summary>
    public string ProcessName { get; init; } = string.Empty;

    /// <summary>Full path to the executable on disk.</summary>
    public string ExecutablePath { get; init; } = string.Empty;

    /// <summary>Icon extracted from the executable; may be null if extraction failed.</summary>
    public BitmapSource? Icon { get; set; }

    /// <summary>
    /// The label shown under the icon tile.
    /// Prefers a short window title; falls back to the process name.
    /// </summary>
    public string DisplayName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(WindowTitle))
            {
                // Trim very long titles to keep the tile readable.
                return WindowTitle.Length > 30
                    ? WindowTitle[..27] + "…"
                    : WindowTitle;
            }
            return ProcessName;
        }
    }
}
