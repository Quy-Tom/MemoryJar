using System.Collections.Generic;
using System.IO;
using System.Windows.Media.Imaging;

namespace MemoryJar.Services;

/// <summary>
/// Bounded LRU cache for user photos. World artwork remains owned by AssetLoader.
/// </summary>
public sealed class PhotoImageCache : IDisposable
{
    public const int MaxEntries = 96;
    public const long MaxDecodedBytes = 64L * 1024 * 1024;

    private readonly object _gate = new();
    private readonly Dictionary<PhotoCacheKey, CacheEntry> _entries = [];
    private readonly LinkedList<PhotoCacheKey> _lru = [];
    private readonly Dictionary<PhotoCacheKey, Task<BitmapSource?>> _inflight = [];
    private long _decodedBytes;
    private bool _disposed;

    public int Count { get { lock (_gate) return _entries.Count; } }
    public long DecodedBytes { get { lock (_gate) return _decodedBytes; } }

    public Task<BitmapSource?> LoadThumbnailAsync(string? path, int displayWidth, int displayHeight, CancellationToken cancellationToken = default)
    {
        var key = CreateKey(path, displayWidth, displayHeight);
        return LoadAsync(key, cancellationToken);
    }

    public Task<BitmapSource?> LoadFullAsync(string? path, CancellationToken cancellationToken = default)
        => LoadAsync(CreateKey(path, 0, 0), cancellationToken);

    public void Invalidate(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        var normalized = Normalize(path);
        lock (_gate)
        {
            foreach (var key in _entries.Keys.Where(key => key.Path.Equals(normalized, StringComparison.OrdinalIgnoreCase)).ToList()) RemoveEntry(key);
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _entries.Clear();
            _lru.Clear();
            _decodedBytes = 0;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _entries.Clear();
            _lru.Clear();
            _inflight.Clear();
            _decodedBytes = 0;
        }
    }

    private Task<BitmapSource?> LoadAsync(PhotoCacheKey key, CancellationToken cancellationToken)
    {
        if (key.Path.Length == 0) return Task.FromResult<BitmapSource?>(null);
        lock (_gate)
        {
            if (_disposed) return Task.FromResult<BitmapSource?>(null);
            if (_entries.TryGetValue(key, out var cached))
            {
                Touch(key, cached);
                return Task.FromResult<BitmapSource?>(cached.Image);
            }
            if (!_inflight.TryGetValue(key, out var task))
            {
                task = DecodeAndCacheAsync(key);
                _inflight[key] = task;
            }
            return task.WaitAsync(cancellationToken);
        }
    }

    private async Task<BitmapSource?> DecodeAndCacheAsync(PhotoCacheKey key)
    {
        BitmapSource? image = null;
        try
        {
            image = await Task.Run(() => Decode(key));
            if (image is not null)
            {
                lock (_gate)
                {
                    if (!_disposed) AddEntry(key, image);
                }
            }
            return image;
        }
        finally
        {
            lock (_gate) _inflight.Remove(key);
        }
    }

    private static BitmapSource? Decode(PhotoCacheKey key)
    {
        try
        {
            if (!File.Exists(key.Path)) return null;
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(key.Path, UriKind.Absolute);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            if (key.DecodeWidth > 0) image.DecodePixelWidth = key.DecodeWidth;
            if (key.DecodeHeight > 0) image.DecodePixelHeight = key.DecodeHeight;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException or ArgumentException or OutOfMemoryException)
        {
            return null;
        }
    }

    private void AddEntry(PhotoCacheKey key, BitmapSource image)
    {
        if (_entries.ContainsKey(key)) return;
        var bytes = Math.Max(1L, (long)image.PixelWidth * image.PixelHeight * 4);
        if (bytes > MaxDecodedBytes) return;
        var node = _lru.AddFirst(key);
        _entries[key] = new CacheEntry(image, bytes, node);
        _decodedBytes += bytes;
        while (_entries.Count > MaxEntries || _decodedBytes > MaxDecodedBytes)
        {
            var last = _lru.Last;
            if (last is null) break;
            RemoveEntry(last.Value);
        }
    }

    private void Touch(PhotoCacheKey key, CacheEntry entry)
    {
        _lru.Remove(entry.Node);
        entry.Node = _lru.AddFirst(key);
    }

    private void RemoveEntry(PhotoCacheKey key)
    {
        if (!_entries.Remove(key, out var entry)) return;
        _lru.Remove(entry.Node);
        _decodedBytes -= entry.Bytes;
    }

    private static PhotoCacheKey CreateKey(string? path, int width, int height)
        => new(string.IsNullOrWhiteSpace(path) ? string.Empty : Normalize(path), Math.Max(0, width), Math.Max(0, height));

    private static string Normalize(string path) => Path.GetFullPath(path);

    private readonly record struct PhotoCacheKey(string Path, int DecodeWidth, int DecodeHeight);
    private sealed class CacheEntry(BitmapSource image, long bytes, LinkedListNode<PhotoCacheKey> node)
    {
        public BitmapSource Image { get; } = image;
        public long Bytes { get; } = bytes;
        public LinkedListNode<PhotoCacheKey> Node { get; set; } = node;
    }
}
