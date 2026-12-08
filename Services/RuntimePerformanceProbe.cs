using System.Text.Json;
using System.IO;

namespace MemoryJar.Services;

public sealed class RuntimePerformanceProbe
{
    private readonly string? _outputPath;
    private readonly DateTimeOffset _startedAt = DateTimeOffset.UtcNow;
    private readonly DateTimeOffset? _measurementStart;
    private readonly DateTimeOffset? _measurementEnd;
    private long _animationCallbacks;
    private long _renderCount;
    private long _memoryCacheRebuilds;
    private long _memoryCacheHits;
    private long _memoryCacheMisses;
    private long _assetCacheHits;
    private long _assetCacheMisses;
    private long _assetCacheEvictions;
    private long _assetCacheEntries;
    private long _assetCacheDecodedBytes;
    private long _jsonReads;
    private long _jsonWrites;
    private long _jsonBytesRead;
    private long _jsonBytesWritten;

    public RuntimePerformanceProbe(string? outputPath, int warmupSeconds = 0, int sampleSeconds = 0)
    {
        _outputPath = outputPath;
        if (!string.IsNullOrWhiteSpace(outputPath) && warmupSeconds > 0 && sampleSeconds > 0)
        {
            _measurementStart = _startedAt.AddSeconds(warmupSeconds);
            _measurementEnd = _measurementStart.Value.AddSeconds(sampleSeconds);
        }
    }

    public bool IsEnabled => !string.IsNullOrWhiteSpace(_outputPath);
    public long AnimationCallbacks => Interlocked.Read(ref _animationCallbacks);
    public long WorldRenderCount => Interlocked.Read(ref _renderCount);
    public long MemoryCacheRebuilds => Interlocked.Read(ref _memoryCacheRebuilds);
    public long MemoryCacheHits => Interlocked.Read(ref _memoryCacheHits);
    public long MemoryCacheMisses => Interlocked.Read(ref _memoryCacheMisses);
    public long AssetCacheHits => Interlocked.Read(ref _assetCacheHits);
    public long AssetCacheMisses => Interlocked.Read(ref _assetCacheMisses);
    public long AssetCacheEvictions => Interlocked.Read(ref _assetCacheEvictions);
    public long AssetCacheEntries => Interlocked.Read(ref _assetCacheEntries);
    public long AssetCacheDecodedBytes => Interlocked.Read(ref _assetCacheDecodedBytes);
    public long JsonReads => Interlocked.Read(ref _jsonReads);
    public long JsonWrites => Interlocked.Read(ref _jsonWrites);
    public long JsonBytesRead => Interlocked.Read(ref _jsonBytesRead);
    public long JsonBytesWritten => Interlocked.Read(ref _jsonBytesWritten);

    private bool IsMeasurementActive => IsEnabled && (!_measurementStart.HasValue || (DateTimeOffset.UtcNow >= _measurementStart && DateTimeOffset.UtcNow < _measurementEnd));
    public void RecordAnimationCallback() { if (IsMeasurementActive) Interlocked.Increment(ref _animationCallbacks); }
    public void RecordWorldRender() { if (IsMeasurementActive) Interlocked.Increment(ref _renderCount); }
    public void RecordMemoryCacheRebuild() { if (IsMeasurementActive) Interlocked.Increment(ref _memoryCacheRebuilds); }
    public void RecordMemoryCacheHit() { if (IsMeasurementActive) Interlocked.Increment(ref _memoryCacheHits); }
    public void RecordMemoryCacheMiss() { if (IsMeasurementActive) Interlocked.Increment(ref _memoryCacheMisses); }
    public void RecordAssetCacheHit() { if (IsMeasurementActive) Interlocked.Increment(ref _assetCacheHits); }
    public void RecordAssetCacheMiss() { if (IsMeasurementActive) Interlocked.Increment(ref _assetCacheMisses); }
    public void RecordAssetCacheEviction() { if (IsMeasurementActive) Interlocked.Increment(ref _assetCacheEvictions); }
    public void RecordAssetCacheResidency(int entries, long decodedBytes)
    {
        if (!IsEnabled) return;
        Interlocked.Exchange(ref _assetCacheEntries, entries);
        Interlocked.Exchange(ref _assetCacheDecodedBytes, decodedBytes);
    }
    public void RecordJsonRead(long bytes) { if (!IsEnabled) return; Interlocked.Increment(ref _jsonReads); Interlocked.Add(ref _jsonBytesRead, Math.Max(0, bytes)); }
    public void RecordJsonWrite(long bytes) { if (!IsEnabled) return; Interlocked.Increment(ref _jsonWrites); Interlocked.Add(ref _jsonBytesWritten, Math.Max(0, bytes)); }

    public void Write()
    {
        if (!IsEnabled || _outputPath is null) return;
        var directory = Path.GetDirectoryName(_outputPath);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        var result = new
        {
            startedAtUtc = _startedAt,
            endedAtUtc = DateTimeOffset.UtcNow,
            measurementStartUtc = _measurementStart,
            measurementEndUtc = _measurementEnd,
            measurementDurationSeconds = _measurementStart.HasValue ? Math.Max(0, (DateTimeOffset.UtcNow < _measurementEnd!.Value ? DateTimeOffset.UtcNow : _measurementEnd.Value).Subtract(_measurementStart.Value).TotalSeconds) : 0,
            animationCallbacks = AnimationCallbacks,
            worldRenderCount = WorldRenderCount,
            memoryCacheRebuilds = MemoryCacheRebuilds,
            memoryCacheHits = MemoryCacheHits,
            memoryCacheMisses = MemoryCacheMisses
            , assetCacheHits = AssetCacheHits,
            assetCacheMisses = AssetCacheMisses,
            assetCacheEvictions = AssetCacheEvictions,
            assetCacheEntries = AssetCacheEntries,
            assetCacheDecodedBytes = AssetCacheDecodedBytes
            , jsonReads = JsonReads,
            jsonWrites = JsonWrites,
            jsonBytesRead = JsonBytesRead,
            jsonBytesWritten = JsonBytesWritten
        };
        File.WriteAllText(_outputPath, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
    }
}
