using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MemoryJar.Services;

namespace MemoryJar.Rendering;

public interface IWorldRenderer { void Render(DrawingContext drawingContext, Size viewport, TimeSpan elapsed); }
public interface IAssetLoader { ImageSource? Load(string relativePath); }

public sealed class AssetLoader : IAssetLoader
{
    private readonly Dictionary<string, ImageSource?> _cache = new(StringComparer.OrdinalIgnoreCase);
    private RuntimePerformanceProbe? _performance;
    private long _decodedBytes;
    public int Count => _cache.Count;
    public long DecodedBytes => _decodedBytes;
    public void SetPerformanceProbe(RuntimePerformanceProbe? performance) => _performance = performance;
    public ImageSource? Load(string relativePath)
    {
        if (_cache.TryGetValue(relativePath, out var cached))
        {
            _performance?.RecordAssetCacheHit();
            return cached;
        }
        _performance?.RecordAssetCacheMiss();
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri($"pack://application:,,,/MemoryJar;component/Assets/{relativePath.TrimStart('/')}", UriKind.Absolute);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            image.EndInit();
            image.Freeze();
            _cache[relativePath] = image;
            _decodedBytes += (long)image.PixelWidth * image.PixelHeight * 4;
            _performance?.RecordAssetCacheResidency(_cache.Count, _decodedBytes);
            return image;
        }
        catch (IOException) { _cache[relativePath] = null; return null; }
        catch (InvalidOperationException) { _cache[relativePath] = null; return null; }
    }

    /// <summary>Drop inactive theme/period entries without touching images still held by callers.</summary>
    public void TrimExcept(IEnumerable<string> activePaths)
    {
        var keep = activePaths.Where(path => !string.IsNullOrWhiteSpace(path)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var path in _cache.Where(item => item.Value is not null && !keep.Contains(item.Key)).Select(item => item.Key).ToList())
        {
            if (_cache[path] is BitmapSource image) _decodedBytes -= (long)image.PixelWidth * image.PixelHeight * 4;
            _cache.Remove(path);
            _performance?.RecordAssetCacheEviction();
        }
        _performance?.RecordAssetCacheResidency(_cache.Count, _decodedBytes);
    }
}

public sealed class SpriteSheetAnimator(SpriteSheetDefinition definition)
{
    public SpriteSheetDefinition Definition { get; } = definition;
    public int FrameAt(TimeSpan elapsed)
    {
        if (Definition.FrameCount <= 1) return 0;
        return (int)(elapsed.TotalSeconds * Definition.FramesPerSecond) % Definition.FrameCount;
    }
    public Int32Rect SourceRect(int frame) => new(frame * Definition.FrameWidth, 0, Definition.FrameWidth, Definition.FrameHeight);
}
