using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using EndTask.Helpers;
using EndTask.Services.Interfaces;

namespace EndTask.Services;

/// <summary>
/// Extracts application icons via Shell32 <c>SHGetFileInfo</c> with an
/// in-process LRU cache so repeated look-ups for the same executable are free.
/// </summary>
public sealed class IconExtractorService : IIconExtractorService
{
    // Simple bounded cache keyed by (path, largeIcon).
    private readonly ConcurrentDictionary<string, BitmapSource?> _cache = new(StringComparer.OrdinalIgnoreCase);
    private const int MaxCacheEntries = 512;

    public BitmapSource? ExtractIcon(string executablePath, bool largeIcon = true)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
            return null;

        string cacheKey = $"{executablePath}|{largeIcon}";

        if (_cache.TryGetValue(cacheKey, out BitmapSource? cached))
            return cached;

        // Cap cache size to avoid unbounded growth.
        if (_cache.Count >= MaxCacheEntries)
            _cache.Clear();

        BitmapSource? bmp = ExtractInternal(executablePath, largeIcon);
        _cache[cacheKey] = bmp;
        return bmp;
    }

    private static BitmapSource? ExtractInternal(string path, bool largeIcon)
    {
        uint flags = NativeMethods.SHGFI_ICON
                   | (largeIcon ? NativeMethods.SHGFI_LARGEICON : NativeMethods.SHGFI_SMALLICON);

        var shfi = new NativeMethods.SHFILEINFO();
        IntPtr result = NativeMethods.SHGetFileInfo(
            path, 0, ref shfi,
            (uint)System.Runtime.InteropServices.Marshal.SizeOf(shfi),
            flags);

        if (result == IntPtr.Zero || shfi.hIcon == IntPtr.Zero)
            return null;

        try
        {
            // Must be done on a thread that has a message pump (UI thread) — callers
            // must ensure this is already marshalled if needed.
            return Application.Current?.Dispatcher.Invoke(() =>
                Imaging.CreateBitmapSourceFromHIcon(
                    shfi.hIcon,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions()))
                ?? CreateBitmapSource(shfi.hIcon);
        }
        catch
        {
            return null;
        }
        finally
        {
            NativeMethods.DestroyIcon(shfi.hIcon);
        }
    }

    private static BitmapSource? CreateBitmapSource(IntPtr hIcon)
    {
        try
        {
            var bmp = Imaging.CreateBitmapSourceFromHIcon(
                hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }
}
