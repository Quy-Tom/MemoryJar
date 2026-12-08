using System.IO;
using MemoryJar.Data;
using MemoryJar.Models;

namespace MemoryJar.Services;

public sealed class TimeCapsuleRepository
{
    private const int MaxCachedJars = 16;
    private static readonly string[] PhotoExtensions = [".png", ".jpg", ".jpeg", ".bmp", ".webp"];
    private readonly JsonFileStore _json;
    private readonly string _dataRoot;
    private readonly SemaphoreSlim _cacheGate = new(1, 1);
    private readonly Dictionary<Guid, IReadOnlyList<TimeCapsule>> _cache = [];
    private readonly LinkedList<Guid> _cacheLru = [];

    public TimeCapsuleRepository(JsonFileStore json, string dataRoot) { _json = json; _dataRoot = dataRoot; }

    public async Task<IReadOnlyList<TimeCapsule>> LoadAsync(Jar jar, CancellationToken cancellationToken = default)
    {
        await _cacheGate.WaitAsync(cancellationToken);
        try
        {
            if (_cache.TryGetValue(jar.Id, out var cached)) { TouchCache(jar.Id); return cached; }
            var path = CapsulesPath(jar.Id);
            var loaded = (IReadOnlyList<TimeCapsule>)(await _json.LoadAsync<List<TimeCapsule>>(path, values => values.All(item => IsValid(item, jar.Id)), cancellationToken) ?? []);
            PutCache(jar.Id, loaded);
            return loaded;
        }
        finally { _cacheGate.Release(); }
    }

    public void ClearCache() { _cache.Clear(); _cacheLru.Clear(); }

    public async Task<TimeCapsule> SaveAsync(Jar jar, TimeCapsule capsule, string? photoSourcePath = null, CancellationToken cancellationToken = default)
    {
        if (capsule.JarId != jar.Id || string.IsNullOrWhiteSpace(capsule.Title) || capsule.Title.Length > 160)
            throw new InvalidDataException("A capsule needs a title and must belong to the selected jar.");
        if (string.IsNullOrWhiteSpace(capsule.Content) || capsule.Content.Length > 20_000)
            throw new InvalidDataException("A capsule needs journal content of 20,000 characters or fewer.");
        var items = (await LoadAsync(jar, cancellationToken)).ToList();
        var existing = items.FirstOrDefault(item => item.Id == capsule.Id);
        if (capsule.UnlockDateLocal.Date <= DateTime.Today && existing is null)
            throw new InvalidDataException("Choose an unlock date in the future.");
        capsule.Id = capsule.Id == Guid.Empty ? Guid.NewGuid() : capsule.Id;
        capsule.CreatedAtUtc = existing?.CreatedAtUtc ?? capsule.CreatedAtUtc;
        capsule.PhotoFileName ??= existing?.PhotoFileName;
        if (existing is null) items.Add(capsule); else items[items.IndexOf(existing)] = capsule;
        if (!string.IsNullOrWhiteSpace(photoSourcePath)) capsule.PhotoFileName = await CopyPhotoAsync(jar.Id, capsule.Id, photoSourcePath, cancellationToken);
        await _json.SaveAtomicAsync(CapsulesPath(jar.Id), items, cancellationToken);
        PutCache(jar.Id, items);
        return capsule;
    }

    public async Task DeleteAsync(Jar jar, Guid capsuleId, CancellationToken cancellationToken = default)
    {
        var items = (await LoadAsync(jar, cancellationToken)).ToList();
        var item = items.FirstOrDefault(value => value.Id == capsuleId);
        if (item is null) return;
        items.Remove(item);
        await _json.SaveAtomicAsync(CapsulesPath(jar.Id), items, cancellationToken);
        PutCache(jar.Id, items);
        if (!string.IsNullOrWhiteSpace(item.PhotoFileName))
        {
            var path = Path.Combine(JarDirectory(jar.Id), item.PhotoFileName.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(path)) File.Delete(path);
        }
    }

    public string? GetPhotoPath(TimeCapsule capsule)
    {
        if (string.IsNullOrWhiteSpace(capsule.PhotoFileName)) return null;
        var path = Path.Combine(JarDirectory(capsule.JarId), capsule.PhotoFileName.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(path) ? path : null;
    }

    private void PutCache(Guid jarId, IReadOnlyList<TimeCapsule> items)
    {
        _cache[jarId] = items;
        TouchCache(jarId);
        while (_cache.Count > MaxCachedJars && _cacheLru.Last is { } last) { _cacheLru.RemoveLast(); _cache.Remove(last.Value); }
    }

    private void TouchCache(Guid jarId)
    {
        _cacheLru.Remove(jarId);
        _cacheLru.AddFirst(jarId);
    }

    private async Task<string> CopyPhotoAsync(Guid jarId, Guid capsuleId, string sourcePath, CancellationToken cancellationToken)
    {
        if (!File.Exists(sourcePath)) throw new FileNotFoundException("The selected photo could not be found.", sourcePath);
        var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (!PhotoExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)) throw new InvalidDataException("Choose a PNG, JPG, JPEG, BMP, or WEBP photo.");
        var mediaDirectory = Path.Combine(JarDirectory(jarId), "media");
        Directory.CreateDirectory(mediaDirectory);
        var fileName = $"capsule-{capsuleId:N}{extension}";
        await using var source = File.OpenRead(sourcePath);
        await using var destination = File.Create(Path.Combine(mediaDirectory, fileName));
        await source.CopyToAsync(destination, cancellationToken);
        return $"media/{fileName}";
    }

    private static bool IsValid(TimeCapsule capsule, Guid jarId) => capsule.Id != Guid.Empty && capsule.JarId == jarId && !string.IsNullOrWhiteSpace(capsule.Title) && capsule.SchemaVersion <= SchemaVersions.Current;
    private string JarDirectory(Guid jarId) => Path.Combine(_dataRoot, "jars", jarId.ToString("N"));
    private string CapsulesPath(Guid jarId) => Path.Combine(JarDirectory(jarId), "capsules.json");
}
