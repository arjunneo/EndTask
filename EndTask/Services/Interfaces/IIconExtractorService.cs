using System.Windows.Media.Imaging;

namespace EndTask.Services.Interfaces;

/// <summary>
/// Extracts the icon associated with a Windows executable.
/// </summary>
public interface IIconExtractorService
{
    /// <summary>
    /// Returns a <see cref="BitmapSource"/> for the given executable path,
    /// or <c>null</c> when the icon cannot be retrieved.
    /// </summary>
    BitmapSource? ExtractIcon(string executablePath, bool largeIcon = true);
}
