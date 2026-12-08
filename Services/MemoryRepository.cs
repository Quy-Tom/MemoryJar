using System.IO;
using MemoryJar.Data;
using MemoryJar.Models;
using MemoryJar.Worlds;

namespace MemoryJar.Services;

public sealed class MemoryRepository
{
    private const int MaxCachedJars = 16;
    private static readonly string[] PhotoExtensions = [".png", ".jpg", ".jpeg", ".bmp", ".webp"];
    private static readonly (double X, double Y)[] GroundPositions =
    [
        (0.15, 0.72), (0.25, 0.80), (0.36, 0.70), (0.46, 0.82),
        (0.57, 0.72), (0.68, 0.84), (0.79, 0.70), (0.88, 0.82)
    ];
    private static readonly (double X, double Y)[] AirPositions =
    [
        (0.18, 0.34), (0.31, 0.46), (0.45, 0.29), (0.58, 0.43),
        (0.72, 0.32), (0.84, 0.48), (0.91, 0.27)
    ];
    private static readonly (double X, double Y)[] PondEdgePositions =
    [
        (0.55, 0.68), (0.64, 0.67), (0.74, 0.69), (0.84, 0.72),
        (0.61, 0.78), (0.78, 0.80)
    ];

    private readonly JsonFileStore _json;
    private readonly string _dataRoot;
    private readonly SemaphoreSlim _cacheGate = new(1, 1);
    private readonly Dictionary<Guid, IReadOnlyList<Memory>> _cache = [];
    private readonly LinkedList<Guid> _cacheLru = [];

    public MemoryRepository(JsonFileStore json, string dataRoot)
    {
        _json = json;
        _dataRoot = dataRoot;
    }

    public async Task<IReadOnlyList<Memory>> LoadAsync(Jar jar, CancellationToken cancellationToken = default)
    {
        await _cacheGate.WaitAsync(cancellationToken);
        try
        {
            if (_cache.TryGetValue(jar.Id, out var cached)) { TouchCache(jar.Id); return cached; }
            var loaded = await LoadUncachedAsync(jar, cancellationToken);
            PutCache(jar.Id, loaded);
            return loaded;
        }
        finally { _cacheGate.Release(); }
    }

    public void ClearCache() { _cache.Clear(); _cacheLru.Clear(); }

    private async Task<IReadOnlyList<Memory>> LoadUncachedAsync(Jar jar, CancellationToken cancellationToken)
    {
        var path = MemoriesPath(jar.Id);
        var memories = await _json.LoadAsync<List<Memory>>(path, values => values.All(memory => IsValid(memory, jar.Id)), cancellationToken) ?? [];
        var changed = false;
        for (var i = 0; i < memories.Count; i++)
        {
            var memory = memories[i];
            if (IsValidPosition(jar.Theme, memory, memories.Take(i))) continue;
            AssignStablePosition(memory, memories.Take(i), jar.Theme);
            changed = true;
        }
        if (changed) await SaveAsync(jar, memories, cancellationToken);
        return memories;
    }

    public async Task<Memory> CreateOrUpdateAsync(Jar jar, Memory memory, string? photoSourcePath = null, CancellationToken cancellationToken = default)
    {
        ValidateInput(memory, jar.Id);
        var memories = (await LoadAsync(jar, cancellationToken)).ToList();
        var existing = memories.FirstOrDefault(item => item.Id == memory.Id);
        if (existing is null)
        {
            memory.Id = memory.Id == Guid.Empty ? Guid.NewGuid() : memory.Id;
            memory.JarId = jar.Id;
            memory.CreatedAtUtc = memory.CreatedAtUtc == default ? DateTime.UtcNow : memory.CreatedAtUtc;
            memory.UpdatedAtUtc = DateTime.UtcNow;
            AssignStablePosition(memory, memories, jar.Theme);
            memories.Add(memory);
        }
        else
        {
            memory.CreatedAtUtc = existing.CreatedAtUtc;
            memory.UpdatedAtUtc = DateTime.UtcNow;
            memory.PhotoFileName ??= existing.PhotoFileName ?? existing.ImageFileName;
            memory.WorldX = existing.WorldX;
            memory.WorldY = existing.WorldY;
            memory.VisualObject = ObjectFor(jar.Theme, memory.Emotion);
            if (!IsValidPosition(jar.Theme, memory, memories.Where(item => item.Id != memory.Id)))
                AssignStablePosition(memory, memories.Where(item => item.Id != memory.Id), jar.Theme);
            var index = memories.IndexOf(existing);
            memories[index] = memory;
        }

        if (!string.IsNullOrWhiteSpace(photoSourcePath))
            memory.PhotoFileName = await CopyPhotoAsync(jar.Id, memory.Id, photoSourcePath, cancellationToken);

        await SaveAsync(jar, memories, cancellationToken);
        return memory;
    }

    public async Task MoveAsync(Jar jar, Memory memory, double x, double y, CancellationToken cancellationToken = default)
    {
        var memories = (await LoadAsync(jar, cancellationToken)).ToList();
        if (memory.JarId != jar.Id || !IsValidPosition(jar.Theme, memory, memories.Where(item => item.Id != memory.Id), x, y))
            throw new InvalidDataException("That part of this world is not a suitable place for this memory.");
        var stored = memories.FirstOrDefault(item => item.Id == memory.Id) ?? throw new InvalidDataException("The memory could not be found.");
        stored.WorldX = x;
        stored.WorldY = y;
        memory.WorldX = x;
        memory.WorldY = y;
        await SaveAsync(jar, memories, cancellationToken);
    }

    public async Task DeleteAsync(Jar jar, Guid memoryId, CancellationToken cancellationToken = default)
    {
        var memories = (await LoadAsync(jar, cancellationToken)).ToList();
        var memory = memories.FirstOrDefault(item => item.Id == memoryId);
        if (memory is null) return;
        memories.Remove(memory);
        await SaveAsync(jar, memories, cancellationToken);
        var attachment = memory.AttachmentPath;
        if (!string.IsNullOrWhiteSpace(attachment))
        {
            var fullPath = Path.Combine(JarDirectory(jar.Id), attachment.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }
    }

    public string? GetPhotoPath(Memory memory)
    {
        if (string.IsNullOrWhiteSpace(memory.AttachmentPath)) return null;
        var path = Path.Combine(JarDirectory(memory.JarId), memory.AttachmentPath.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(path) ? path : null;
    }

    private async Task SaveAsync(Jar jar, IReadOnlyCollection<Memory> memories, CancellationToken cancellationToken)
    {
        await _json.SaveAtomicAsync(MemoriesPath(jar.Id), memories, cancellationToken);
        var world = await _json.LoadAsync<WorldState>(WorldPath(jar.Id), value => value.JarId == jar.Id && value.SchemaVersion <= SchemaVersions.Current, cancellationToken) ?? new WorldState { JarId = jar.Id };
        world.JarId = jar.Id;
        world.Experience = memories.Count;
        world.UnlockedDecorationCount = memories.Count / 3;
        world.LastOpenedAtUtc = DateTime.UtcNow;
        await _json.SaveAtomicAsync(WorldPath(jar.Id), world, cancellationToken);
        PutCache(jar.Id, memories.ToList());
    }

    private void PutCache(Guid jarId, IReadOnlyList<Memory> memories)
    {
        _cache[jarId] = memories;
        TouchCache(jarId);
        while (_cache.Count > MaxCachedJars && _cacheLru.Last is { } last) { _cacheLru.RemoveLast(); _cache.Remove(last.Value); }
    }

    private void TouchCache(Guid jarId)
    {
        _cacheLru.Remove(jarId);
        _cacheLru.AddFirst(jarId);
    }

    private async Task<string> CopyPhotoAsync(Guid jarId, Guid memoryId, string sourcePath, CancellationToken cancellationToken)
    {
        if (!File.Exists(sourcePath)) throw new FileNotFoundException("The selected photo could not be found.", sourcePath);
        var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (!PhotoExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)) throw new InvalidDataException("Choose a PNG, JPG, JPEG, BMP, or WEBP photo.");
        var mediaDirectory = Path.Combine(JarDirectory(jarId), "media");
        Directory.CreateDirectory(mediaDirectory);
        var fileName = $"{memoryId:N}{extension}";
        await using var source = File.OpenRead(sourcePath);
        await using var destination = File.Create(Path.Combine(mediaDirectory, fileName));
        await source.CopyToAsync(destination, cancellationToken);
        return $"media/{fileName}";
    }

    private void AssignStablePosition(Memory memory, IEnumerable<Memory> existing, JarTheme theme)
    {
        var definition = WorldThemeRegistry.Get(theme);
        var positions = PositionsFor(memory, definition);
        var start = Math.Abs(memory.Id.GetHashCode()) % positions.Length;
        for (var offset = 0; offset < positions.Length; offset++)
        {
            var candidate = positions[(start + offset) % positions.Length];
            if (IsValidPosition(theme, memory, existing, candidate.X, candidate.Y) && existing.All(item => Distance(item.WorldX, item.WorldY, candidate.X, candidate.Y) >= definition.Placement.CollisionRadius))
            {
                memory.WorldX = candidate.X;
                memory.WorldY = candidate.Y;
                return;
            }
        }
        var fallback = positions[start];
        memory.WorldX = fallback.X;
        memory.WorldY = fallback.Y;
    }

    private static (double X, double Y)[] PositionsFor(Memory memory, WorldThemeDefinition definition)
    {
        var objectDefinition = definition.ObjectFor(memory.Emotion);
        if (objectDefinition.Airborne) return definition.Placement.AirPoints.ToArray();
        return objectDefinition.EdgePlaced
            ? definition.Placement.EdgePoints.Concat(definition.Placement.GroundPoints).ToArray()
            : definition.Placement.GroundPoints.ToArray();
    }

    public static bool IsValidPosition(Memory memory, IEnumerable<Memory> existing, double? x = null, double? y = null)
        => IsValidPosition(JarTheme.Sakura, memory, existing, x, y);

    public static bool IsValidPosition(JarTheme theme, Memory memory, IEnumerable<Memory> existing, double? x = null, double? y = null)
    {
        var definition = WorldThemeRegistry.Get(theme);
        var px = x ?? memory.WorldX;
        var py = y ?? memory.WorldY;
        if (px is < 0.06 or > 0.94 || py is < 0.14 or > 0.93) return false;
        var airborne = definition.ObjectFor(memory.Emotion).Airborne;
        var validZone = airborne
            ? py <= 0.56
            : definition.ObjectFor(memory.Emotion).EdgePlaced
                ? (py >= 0.63 && py <= 0.74) || py >= 0.76
                : py >= 0.64;
        if (!validZone) return false;
        if (definition.Placement.Exclusions.Any(exclusion =>
            px >= exclusion.X - definition.Placement.CollisionRadius &&
            px <= exclusion.X + exclusion.Width + definition.Placement.CollisionRadius &&
            py >= exclusion.Y - definition.Placement.CollisionRadius &&
            py <= exclusion.Y + exclusion.Height + definition.Placement.CollisionRadius)) return false;
        return existing.All(item => item.Id == memory.Id || Distance(item.WorldX, item.WorldY, px, py) >= definition.Placement.CollisionRadius);
    }

    private static double Distance(double x1, double y1, double x2, double y2) => Math.Sqrt(Math.Pow(x1 - x2, 2) + Math.Pow(y1 - y2, 2));
    public static VisualObjectType ObjectFor(MemoryEmotion emotion) => WorldThemeRegistry.Get(JarTheme.Sakura).ObjectFor(emotion).ObjectType;
    public static VisualObjectType ObjectFor(JarTheme theme, MemoryEmotion emotion) => WorldThemeRegistry.Get(theme).ObjectFor(emotion).ObjectType;

    private static bool IsValid(Memory memory, Guid jarId) => memory.Id != Guid.Empty && memory.JarId == jarId && !string.IsNullOrWhiteSpace(memory.Title) && memory.SchemaVersion <= SchemaVersions.Current;
    private static void ValidateInput(Memory memory, Guid jarId)
    {
        if (jarId == Guid.Empty || memory.JarId != jarId) throw new InvalidDataException("This memory is not associated with the selected jar.");
        if (string.IsNullOrWhiteSpace(memory.Title) || memory.Title.Trim().Length > 160) throw new InvalidDataException("A memory title is required and must be 160 characters or fewer.");
        if (memory.Content.Trim().Length > 20_000) throw new InvalidDataException("A memory can contain at most 20,000 characters.");
    }
    private string JarDirectory(Guid jarId) => Path.Combine(_dataRoot, "jars", jarId.ToString("N"));
    private string MemoriesPath(Guid jarId) => Path.Combine(JarDirectory(jarId), "memories.json");
    private string WorldPath(Guid jarId) => Path.Combine(JarDirectory(jarId), "world.json");
}
