using System.IO.Compression;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using MemoryJar.Data;
using MemoryJar.Models;
using MemoryJar.Worlds;

namespace MemoryJar.Services;

/// <summary>Offline, validated import/export for portable .memoryjar files.</summary>
public sealed class JarSharingService
{
    private const int CurrentFormat = 1;
    private const int MaxEntries = 5000;
    private const long MaxExpandedBytes = 1_000_000_000;
    private static readonly string[] AllowedPhotoExtensions = [".png", ".jpg", ".jpeg", ".bmp", ".webp"];
    private readonly JsonFileStore _json;
    private readonly string _dataRoot;
    private readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.General)
    {
        WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public JarSharingService(JsonFileStore json, string dataRoot) { _json = json; _dataRoot = dataRoot; }

    public async Task ExportAsync(Jar jar, IReadOnlyCollection<Memory> sourceMemories,
        IReadOnlyCollection<TimeCapsule> sourceCapsules, string archivePath, JarShareOptions options,
        CancellationToken cancellationToken = default)
    {
        ValidateJar(jar);
        var memories = sourceMemories.Where(memory => memory.JarId == jar.Id).ToList();
        if (options.Mode == JarShareMode.SelectedMemories || (options.Mode == JarShareMode.Gift && options.SelectedMemoryIds.Count > 0))
        {
            var selected = options.SelectedMemoryIds.ToHashSet();
            memories = memories.Where(memory => selected.Contains(memory.Id)).ToList();
        }
        var capsules = options.IncludeOpenedCapsules
            ? sourceCapsules.Where(capsule => capsule.JarId == jar.Id && capsule.OpenedAtUtc is not null).ToList()
            : [];
        var exportedJar = Clone(jar);
        exportedJar.ShelfPage = -1; exportedJar.ShelfSlot = -1;
        if (!options.IncludeSpirit) exportedJar.Spirit = null;
        var world = await LoadWorldAsync(jar.Id, cancellationToken);
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["jar.json"] = Serialize(exportedJar),
            ["memories.json"] = Serialize(memories),
            ["capsules.json"] = Serialize(capsules),
            ["world.json"] = Serialize(world)
        };
        var sourceMedia = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (options.IncludePhotos)
        {
            foreach (var memory in memories)
                AddAttachment(memory.AttachmentPath, $"media/{Path.GetFileName(memory.AttachmentPath ?? string.Empty)}", sourceMedia, jar.Id);
            foreach (var capsule in capsules)
                AddAttachment(capsule.PhotoFileName, $"media/{Path.GetFileName(capsule.PhotoFileName ?? string.Empty)}", sourceMedia, jar.Id);
        }
        var manifestFiles = files.Select(item => new JarShareFileEntry { Path = item.Key, Size = item.Value.LongLength, Sha256 = Hash(item.Value) }).ToList();
        foreach (var item in sourceMedia)
            manifestFiles.Add(new JarShareFileEntry { Path = item.Key, Size = new FileInfo(item.Value).Length, Sha256 = await ComputeHashAsync(item.Value, cancellationToken) });
        var manifest = new JarShareManifest
        {
            SourceJarId = jar.Id, JarName = jar.Name, Theme = jar.Theme, Mode = options.Mode,
            IncludesPhotos = options.IncludePhotos, IncludesSpirit = options.IncludeSpirit,
            IncludesOpenedCapsules = capsules.Count > 0, Gift = options.Mode == JarShareMode.Gift ? options.Gift : null,
            MemoryCount = memories.Count, CapsuleCount = capsules.Count,
            Files = manifestFiles
        };
        files["manifest.json"] = Serialize(manifest);
        await WriteArchiveAsync(files, sourceMedia, archivePath, cancellationToken);
    }

    public async Task<JarSharePreview> PreviewAsync(string archivePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(archivePath)) throw new FileNotFoundException("The selected Memory Jar file could not be found.", archivePath);
        using var archive = ZipFile.OpenRead(archivePath);
        ValidateEntries(archive);
        var manifest = await ReadJsonEntryAsync<JarShareManifest>(archive, "manifest.json", cancellationToken)
            ?? throw new InvalidDataException("The Memory Jar manifest is missing.");
        ValidateManifest(manifest);
        foreach (var file in manifest.Files)
        {
            var entry = archive.GetEntry(file.Path) ?? throw new InvalidDataException($"The package is missing '{file.Path}'.");
            if (entry.Length != file.Size) throw new InvalidDataException($"The package size for '{file.Path}' is invalid.");
            await using var stream = entry.Open();
            if (Hash(stream) != file.Sha256) throw new InvalidDataException($"The package checksum for '{file.Path}' is invalid.");
        }
        var jar = await ReadJsonEntryAsync<Jar>(archive, "jar.json", cancellationToken) ?? throw new InvalidDataException("Jar metadata is missing.");
        ValidateJar(jar);
        if (!WorldThemeRegistry.Supported.Any(theme => theme.Theme == manifest.Theme)) throw new InvalidDataException("This world theme is not supported by this version.");
        return new JarSharePreview { ArchivePath = Path.GetFullPath(archivePath), Manifest = manifest };
    }

    public async Task<JarShareImportResult> ImportAsync(JarSharePreview preview, string importedName, int shelfPage, int shelfSlot, CancellationToken cancellationToken = default)
    {
        var checkedPreview = await PreviewAsync(preview.ArchivePath, cancellationToken);
        var importRoot = Path.Combine(_dataRoot, "jars", ".import-" + Guid.NewGuid().ToString("N"));
        var finalId = Guid.NewGuid();
        var finalRoot = Path.Combine(_dataRoot, "jars", finalId.ToString("N"));
        Directory.CreateDirectory(importRoot);
        try
        {
            using var archive = ZipFile.OpenRead(checkedPreview.ArchivePath);
            var oldJar = await ReadJsonEntryAsync<Jar>(archive, "jar.json", cancellationToken) ?? throw new InvalidDataException("Jar metadata is missing.");
            var memories = await ReadJsonEntryAsync<List<Memory>>(archive, "memories.json", cancellationToken) ?? [];
            var capsules = await ReadJsonEntryAsync<List<TimeCapsule>>(archive, "capsules.json", cancellationToken) ?? [];
            var world = await ReadJsonEntryAsync<WorldState>(archive, "world.json", cancellationToken) ?? new WorldState();
            var idMap = memories.ToDictionary(item => item.Id, _ => Guid.NewGuid());
            var importedJar = Clone(oldJar);
            importedJar.Id = finalId; importedJar.Name = string.IsNullOrWhiteSpace(importedName) ? oldJar.Name : importedName.Trim();
            importedJar.ShelfPage = shelfPage; importedJar.ShelfSlot = shelfSlot; importedJar.CreatedAtUtc = DateTime.UtcNow; importedJar.UpdatedAtUtc = DateTime.UtcNow;
            if (importedJar.Spirit is not null) { importedJar.Spirit = Clone(importedJar.Spirit); importedJar.Spirit.Id = Guid.NewGuid(); importedJar.Spirit.JarId = finalId; }
            else importedJar.Spirit = MemorySpirit.CreateDefault(finalId, importedJar.Theme);
            foreach (var memory in memories)
            {
                var oldId = memory.Id; memory.Id = idMap[oldId]; memory.JarId = finalId;
                if (!string.IsNullOrWhiteSpace(memory.AttachmentPath)) memory.PhotoFileName = await CopyEntryMediaAsync(archive, importRoot, memory.AttachmentPath, memory.Id, false, cancellationToken);
            }
            foreach (var capsule in capsules)
            {
                capsule.Id = Guid.NewGuid(); capsule.JarId = finalId;
                if (capsule.ConvertedMemoryId is { } oldMemory && idMap.TryGetValue(oldMemory, out var newMemory)) capsule.ConvertedMemoryId = newMemory; else capsule.ConvertedMemoryId = null;
                if (!string.IsNullOrWhiteSpace(capsule.PhotoFileName)) capsule.PhotoFileName = await CopyEntryMediaAsync(archive, importRoot, capsule.PhotoFileName, capsule.Id, true, cancellationToken);
            }
            world.JarId = finalId;
            await WriteJsonAsync(Path.Combine(importRoot, "jar.json"), importedJar, cancellationToken);
            await WriteJsonAsync(Path.Combine(importRoot, "memories.json"), memories, cancellationToken);
            await WriteJsonAsync(Path.Combine(importRoot, "capsules.json"), capsules, cancellationToken);
            await WriteJsonAsync(Path.Combine(importRoot, "world.json"), world, cancellationToken);
            await _json.OperationGate.WaitAsync(cancellationToken);
            try { Directory.Move(importRoot, finalRoot); }
            finally { _json.OperationGate.Release(); }
            return new JarShareImportResult { Jar = importedJar, Memories = memories, Capsules = capsules };
        }
        catch { if (Directory.Exists(importRoot)) Directory.Delete(importRoot, true); throw; }
    }

    private async Task<string?> CopyEntryMediaAsync(ZipArchive archive, string root, string original, Guid id, bool capsule, CancellationToken cancellationToken)
    {
        var source = "media/" + Path.GetFileName(original);
        var entry = archive.GetEntry(source) ?? throw new InvalidDataException($"Attachment '{original}' is missing.");
        var extension = Path.GetExtension(source).ToLowerInvariant();
        if (!AllowedPhotoExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)) throw new InvalidDataException("The package contains an unsupported attachment type.");
        var name = capsule ? $"capsule-{id:N}{extension}" : $"{id:N}{extension}";
        var relative = "media/" + name;
        var path = Path.Combine(root, "media", name); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var input = entry.Open(); await using var output = File.Create(path); await input.CopyToAsync(output, cancellationToken);
        return relative;
    }

    private void AddAttachment(string? relative, string packagePath, Dictionary<string, string> result, Guid jarId)
    {
        if (string.IsNullOrWhiteSpace(relative)) return;
        var safe = relative.Replace('/', Path.DirectorySeparatorChar);
        var full = Path.GetFullPath(Path.Combine(_dataRoot, "jars", jarId.ToString("N"), safe));
        var root = Path.GetFullPath(Path.Combine(_dataRoot, "jars", jarId.ToString("N"))) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(full)) throw new InvalidDataException("A selected attachment could not be found safely.");
        if (!AllowedPhotoExtensions.Contains(Path.GetExtension(full), StringComparer.OrdinalIgnoreCase)) throw new InvalidDataException("A selected attachment has an unsupported type.");
        result[packagePath] = full;
    }

    private async Task WriteArchiveAsync(Dictionary<string, byte[]> files, Dictionary<string, string> media, string target, CancellationToken cancellationToken)
    {
        var fullTarget = Path.GetFullPath(target); Directory.CreateDirectory(Path.GetDirectoryName(fullTarget)!);
        var temp = fullTarget + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, true))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var pair in files)
                {
                    var entry = archive.CreateEntry(pair.Key, CompressionLevel.Fastest);
                    await using var output = entry.Open(); await output.WriteAsync(pair.Value, cancellationToken);
                }
                foreach (var pair in media)
                {
                    var entry = archive.CreateEntry(pair.Key, CompressionLevel.Fastest);
                    await using var input = new FileStream(pair.Value, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
                    await using var output = entry.Open();
                    await input.CopyToAsync(output, 81920, cancellationToken);
                }
            }
            using (var check = ZipFile.OpenRead(temp)) ValidateEntries(check);
            File.Move(temp, fullTarget, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    private static void ValidateManifest(JarShareManifest manifest)
    {
        if (manifest.FormatVersion != CurrentFormat || manifest.DataSchemaVersion > SchemaVersions.Current) throw new InvalidDataException("This Memory Jar package format is not supported.");
        if (manifest.Files.Count > MaxEntries || manifest.MemoryCount < 0 || manifest.CapsuleCount < 0) throw new InvalidDataException("The package manifest is invalid.");
        if (manifest.Files.Any(file => string.IsNullOrWhiteSpace(file.Path) || file.Path.Contains("..", StringComparison.Ordinal) || Path.IsPathRooted(file.Path) || file.Path.Equals("manifest.json", StringComparison.OrdinalIgnoreCase))) throw new InvalidDataException("The package contains an unsafe path.");
    }

    private static void ValidateEntries(ZipArchive archive)
    {
        if (archive.Entries.Count > MaxEntries) throw new InvalidDataException("The package contains too many files.");
        long total = 0;
        foreach (var entry in archive.Entries)
        {
            var path = entry.FullName.Replace('\\', '/');
            if (path.Contains("..", StringComparison.Ordinal) || Path.IsPathRooted(path) || path.StartsWith("/", StringComparison.Ordinal)) throw new InvalidDataException("The package contains an unsafe path.");
            total += entry.Length; if (total > MaxExpandedBytes) throw new InvalidDataException("The package is too large.");
        }
    }

    private static void ValidateJar(Jar jar) { if (jar.Id == Guid.Empty || string.IsNullOrWhiteSpace(jar.Name) || jar.SchemaVersion > SchemaVersions.Current) throw new InvalidDataException("The package jar metadata is invalid."); }
    private async Task<WorldState> LoadWorldAsync(Guid jarId, CancellationToken token) => await _json.LoadAsync<WorldState>(Path.Combine(_dataRoot, "jars", jarId.ToString("N"), "world.json"), value => value.JarId == jarId, token) ?? new WorldState { JarId = jarId };
    private byte[] Serialize<T>(T value) => JsonSerializer.SerializeToUtf8Bytes(value, _options);
    private async Task WriteJsonAsync<T>(string path, T value, CancellationToken token) => await File.WriteAllBytesAsync(path, Serialize(value), token);
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static string Hash(Stream stream) { using var sha = SHA256.Create(); return Convert.ToHexString(sha.ComputeHash(stream)); }
    private static async Task<string> ComputeHashAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
    }
    private static T Clone<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))!;
    private static async Task<T?> ReadJsonEntryAsync<T>(ZipArchive archive, string name, CancellationToken token)
    { var entry = archive.GetEntry(name) ?? throw new InvalidDataException($"The package is missing '{name}'."); await using var stream = entry.Open(); return await JsonSerializer.DeserializeAsync<T>(stream, new JsonSerializerOptions(JsonSerializerDefaults.General) { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Converters = { new JsonStringEnumConverter() } }, token); }
}
