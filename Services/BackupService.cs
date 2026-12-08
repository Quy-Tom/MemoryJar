using System.IO.Compression;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using MemoryJar.Data;
using MemoryJar.Models;

namespace MemoryJar.Services;

public enum BackupType { Manual, Automatic, Safety }

public sealed class BackupManifest
{
    public int FormatVersion { get; set; } = 1;
    public string ApplicationVersion { get; set; } = Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "unknown";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public int DataSchemaVersion { get; set; } = SchemaVersions.Current;
    public BackupType BackupType { get; set; }
    public int JarCount { get; set; }
    public int MemoryCount { get; set; }
    public long TotalBytes { get; set; }
    public List<BackupFileEntry> Files { get; set; } = [];
}

public sealed class BackupFileEntry
{
    public string Path { get; set; } = string.Empty;
    public long Size { get; set; }
    public string Sha256 { get; set; } = string.Empty;
}

public sealed record BackupPreview(string ArchivePath, BackupManifest Manifest, bool ChecksumsValid);

public sealed class BackupService
{
    private const string ManifestPath = "manifest.json";
    private const int MaxEntries = 10_000;
    private const long MaxExpandedBytes = 2L * 1024 * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.General)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };
    private readonly JsonFileStore _json;
    private readonly string _dataRoot;

    public BackupService(JsonFileStore json, string dataRoot) { _json = json; _dataRoot = dataRoot; }

    public async Task<BackupManifest> CreateAsync(string archivePath, BackupType type, bool overwriteExisting = false, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(archivePath)) throw new ArgumentException("Choose a backup destination.", nameof(archivePath));
        archivePath = Path.GetFullPath(archivePath);
        if (!archivePath.EndsWith(".memorybackup", StringComparison.OrdinalIgnoreCase)) archivePath += ".memorybackup";
        var parent = Path.GetDirectoryName(archivePath) ?? throw new InvalidDataException("The backup destination is invalid.");
        Directory.CreateDirectory(parent);
        var temp = archivePath + ".tmp-" + Guid.NewGuid().ToString("N");
        await _json.OperationGate.WaitAsync(cancellationToken);
        try
        {
            var files = EnumerateDataFiles();
            if (files.Count > MaxEntries) throw new InvalidDataException("The data set contains too many files for one backup.");
            var manifest = new BackupManifest { BackupType = type, CreatedAtUtc = DateTime.UtcNow };
            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var info = new FileInfo(file.FullPath);
                var hash = await ComputeHashAsync(file.FullPath, cancellationToken);
                manifest.Files.Add(new BackupFileEntry { Path = file.RelativePath, Size = info.Length, Sha256 = hash });
                manifest.TotalBytes += info.Length;
                if (file.RelativePath.EndsWith("/jar.json", StringComparison.OrdinalIgnoreCase)) manifest.JarCount++;
                if (file.RelativePath.EndsWith("/memories.json", StringComparison.OrdinalIgnoreCase) && TryReadMemoryCount(file.FullPath, out var count)) manifest.MemoryCount += count;
            }
            await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 64 * 1024, true))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var file in files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var entry = archive.CreateEntry(file.RelativePath, CompressionLevel.Optimal);
                    await using var source = new FileStream(file.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, true);
                    await using var target = entry.Open();
                    await source.CopyToAsync(target, 64 * 1024, cancellationToken);
                }
                var manifestEntry = archive.CreateEntry(ManifestPath, CompressionLevel.Optimal);
                await using var manifestStream = manifestEntry.Open();
                await JsonSerializer.SerializeAsync(manifestStream, manifest, JsonOptions, cancellationToken);
            }
            await VerifyAsync(temp, cancellationToken);
            if (File.Exists(archivePath) && !overwriteExisting) throw new IOException("A backup with this name already exists.");
            File.Move(temp, archivePath, overwriteExisting);
            return manifest;
        }
        finally
        {
            _json.OperationGate.Release();
            TryDelete(temp);
        }
    }

    public async Task<BackupPreview> PreviewAsync(string archivePath, CancellationToken cancellationToken = default)
    {
        var manifest = await ReadAndValidateManifestAsync(archivePath, cancellationToken);
        await VerifyAsync(archivePath, cancellationToken);
        return new BackupPreview(Path.GetFullPath(archivePath), manifest, true);
    }

    public async Task RestoreAsync(string archivePath, CancellationToken cancellationToken = default)
    {
        var preview = await PreviewAsync(archivePath, cancellationToken);
        var currentSettings = await LoadCurrentSettingsAsync(cancellationToken);
        var parent = Directory.GetParent(_dataRoot)?.FullName ?? throw new InvalidDataException("The data directory has no parent.");
        var staging = Path.Combine(parent, "MemoryJar.restore-" + Guid.NewGuid().ToString("N"));
        var oldRoot = _dataRoot + ".restore-old-" + Guid.NewGuid().ToString("N");
        var safetyPath = Path.Combine(parent, "MemoryJar-safety-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".memorybackup");
        Directory.CreateDirectory(staging);
        try
        {
            await ExtractAndValidateAsync(preview.ArchivePath, preview.Manifest, staging, cancellationToken);
            PreserveMachineLocalBackupSettings(staging, currentSettings);
            await CreateAsync(safetyPath, BackupType.Safety, false, cancellationToken);
            await _json.OperationGate.WaitAsync(cancellationToken);
            var liveMoved = false;
            try
            {
                if (Directory.Exists(_dataRoot)) { Directory.Move(_dataRoot, oldRoot); liveMoved = true; }
                Directory.Move(staging, _dataRoot);
                staging = string.Empty;
            }
            catch
            {
                if (liveMoved && Directory.Exists(_dataRoot)) Directory.Delete(_dataRoot, true);
                if (liveMoved && Directory.Exists(oldRoot) && !Directory.Exists(_dataRoot)) Directory.Move(oldRoot, _dataRoot);
                throw;
            }
            finally { _json.OperationGate.Release(); }
            TryDeleteDirectory(oldRoot);
        }
        finally { TryDeleteDirectory(staging); }
    }

    public async Task<IReadOnlyList<BackupPreview>> GetManagedHistoryAsync(string directory, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(directory)) return [];
        var result = new List<BackupPreview>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.memorybackup", SearchOption.TopDirectoryOnly).OrderByDescending(File.GetCreationTimeUtc))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try { result.Add(await PreviewAsync(file, cancellationToken)); } catch { }
        }
        return result;
    }

    public async Task RunAutomaticIfDueAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        if (!settings.AutomaticBackupsEnabled || settings.AutomaticBackupFrequency == AutomaticBackupFrequency.Disabled) return;
        var interval = settings.AutomaticBackupFrequency == AutomaticBackupFrequency.Daily ? TimeSpan.FromDays(1) : TimeSpan.FromDays(7);
        if (settings.LastAutomaticBackupUtc is { } last && DateTime.UtcNow - last < interval) return;
        var directory = string.IsNullOrWhiteSpace(settings.BackupDestination) ? Path.Combine(_dataRoot, "backups") : settings.BackupDestination;
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"auto-{DateTime.Now:yyyyMMdd-HHmmss}.memorybackup");
        await CreateAsync(path, BackupType.Automatic, false, cancellationToken);
        settings.LastAutomaticBackupUtc = DateTime.UtcNow;
        var automatic = Directory.EnumerateFiles(directory, "auto-*.memorybackup").OrderByDescending(File.GetCreationTimeUtc).ToList();
        foreach (var old in automatic.Skip(Math.Clamp(settings.AutomaticBackupRetention, 1, 100))) TryDelete(old);
    }

    private async Task<BackupManifest> ReadAndValidateManifestAsync(string archivePath, CancellationToken cancellationToken)
    {
        if (!File.Exists(archivePath)) throw new FileNotFoundException("The backup archive could not be found.", archivePath);
        using var archive = ZipFile.OpenRead(archivePath);
        ValidateEntries(archive);
        var manifestEntry = archive.GetEntry(ManifestPath) ?? throw new InvalidDataException("The backup manifest is missing.");
        await using var stream = manifestEntry.Open();
        var manifest = await JsonSerializer.DeserializeAsync<BackupManifest>(stream, JsonOptions, cancellationToken) ?? throw new InvalidDataException("The backup manifest is invalid.");
        if (manifest.FormatVersion != 1 || manifest.DataSchemaVersion > SchemaVersions.Current) throw new InvalidDataException("This backup uses an unsupported schema version.");
        return manifest;
    }

    private async Task VerifyAsync(string archivePath, CancellationToken cancellationToken)
    {
        var manifest = await ReadAndValidateManifestAsync(archivePath, cancellationToken);
        using var archive = ZipFile.OpenRead(archivePath);
        foreach (var expected in manifest.Files)
        {
            var entry = archive.GetEntry(expected.Path) ?? throw new InvalidDataException($"Backup entry missing: {expected.Path}");
            if (entry.Length != expected.Size) throw new InvalidDataException($"Backup size mismatch: {expected.Path}");
            await using var stream = entry.Open();
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
            if (!hash.Equals(expected.Sha256, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException($"Backup checksum mismatch: {expected.Path}");
        }
    }

    private async Task ExtractAndValidateAsync(string archivePath, BackupManifest manifest, string staging, CancellationToken cancellationToken)
    {
        using var archive = ZipFile.OpenRead(archivePath);
        foreach (var expected in manifest.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var entry = archive.GetEntry(expected.Path) ?? throw new InvalidDataException($"Backup entry missing: {expected.Path}");
            var target = Path.Combine(staging, expected.Path.Replace('/', Path.DirectorySeparatorChar));
            var full = Path.GetFullPath(target);
            if (!full.StartsWith(Path.GetFullPath(staging) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The backup contains a path traversal entry.");
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await using var input = entry.Open();
            await using var output = new FileStream(full, FileMode.CreateNew, FileAccess.Write, FileShare.None, 64 * 1024, true);
            await input.CopyToAsync(output, 64 * 1024, cancellationToken);
        }
        await ValidateStagedModelsAsync(staging, cancellationToken);
    }

    private async Task ValidateStagedModelsAsync(string staging, CancellationToken cancellationToken)
    {
        var settingsPath = Path.Combine(staging, "settings.json");
        if (File.Exists(settingsPath)) await ValidateJsonAsync<AppSettings>(settingsPath, value => value.SchemaVersion <= SchemaVersions.Current && value.TargetFps is 15 or 30 or 60, cancellationToken);
        var jarsRoot = Path.Combine(staging, "jars");
        if (!Directory.Exists(jarsRoot)) return;
        foreach (var jarFile in Directory.EnumerateFiles(jarsRoot, "jar.json", SearchOption.AllDirectories))
        {
            var jar = await DeserializeAsync<Jar>(jarFile, cancellationToken);
            if (jar is null || jar.Id == Guid.Empty || jar.SchemaVersion > SchemaVersions.Current) throw new InvalidDataException("The backup contains invalid jar metadata.");
            var folder = Path.GetDirectoryName(jarFile)!;
            foreach (var memoryFile in new[] { Path.Combine(folder, "memories.json"), Path.Combine(folder, "capsules.json") }.Where(File.Exists))
                await ValidateJsonArrayReferencesAsync(memoryFile, folder, jar.Id, cancellationToken);
        }
    }

    private static async Task ValidateJsonArrayReferencesAsync(string path, string jarFolder, Guid jarId, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Array) throw new InvalidDataException("A backup collection file is malformed.");
        foreach (var element in document.RootElement.EnumerateArray())
        {
            if (!element.TryGetProperty("jarId", out var id) || !Guid.TryParse(id.GetString(), out var actual) || actual != jarId) throw new InvalidDataException("A backup record references the wrong jar.");
            foreach (var property in new[] { "photoFileName", "imageFileName", "audioFileName" })
            {
                if (!element.TryGetProperty(property, out var attachment) || attachment.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(attachment.GetString())) continue;
                var relative = attachment.GetString()!.Replace('\\', '/');
                var full = Path.GetFullPath(Path.Combine(jarFolder, relative.Replace('/', Path.DirectorySeparatorChar)));
                if (relative.StartsWith('/') || Path.IsPathRooted(relative) || relative.Split('/').Any(part => part == "..") || !full.StartsWith(Path.GetFullPath(jarFolder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(full)) throw new InvalidDataException("A backup attachment reference is unsafe or missing.");
            }
        }
    }

    private static async Task ValidateJsonAsync<T>(string path, Func<T, bool> valid, CancellationToken cancellationToken)
    {
        var value = await DeserializeAsync<T>(path, cancellationToken);
        if (value is null || !valid(value)) throw new InvalidDataException("A backup JSON file is invalid.");
    }
    private static async Task<T?> DeserializeAsync<T>(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
    }

    private async Task<AppSettings> LoadCurrentSettingsAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(_dataRoot, "settings.json");
        if (!File.Exists(path)) return new AppSettings();
        try { return await DeserializeAsync<AppSettings>(path, cancellationToken) ?? new AppSettings(); }
        catch (JsonException) { return new AppSettings(); }
        catch (IOException) { return new AppSettings(); }
    }

    private static void PreserveMachineLocalBackupSettings(string staging, AppSettings current)
    {
        var path = Path.Combine(staging, "settings.json");
        var restored = File.Exists(path) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions) ?? new AppSettings() : new AppSettings();
        restored.BackupDestination = current.BackupDestination;
        restored.AutomaticBackupsEnabled = current.AutomaticBackupsEnabled;
        restored.AutomaticBackupFrequency = current.AutomaticBackupFrequency;
        restored.AutomaticBackupRetention = current.AutomaticBackupRetention;
        restored.LastAutomaticBackupUtc = current.LastAutomaticBackupUtc;
        File.WriteAllText(path, JsonSerializer.Serialize(restored, JsonOptions));
    }

    private List<(string FullPath, string RelativePath)> EnumerateDataFiles()
    {
        if (!Directory.Exists(_dataRoot)) return [];
        var root = Path.GetFullPath(_dataRoot) + Path.DirectorySeparatorChar;
        return EnumerateFilesWithoutReparsePoints(_dataRoot)
            .Where(path => !File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
            .Select(path => (FullPath: path, RelativePath: Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/')))
            .Where(item => !item.RelativePath.StartsWith("backups/", StringComparison.OrdinalIgnoreCase) && !item.RelativePath.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) && !item.RelativePath.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
            .OrderBy(item => item.RelativePath, StringComparer.OrdinalIgnoreCase).ToList();
    }
    private static IEnumerable<string> EnumerateFilesWithoutReparsePoints(string directory)
    {
        foreach (var file in Directory.EnumerateFiles(directory)) yield return file;
        foreach (var child in Directory.EnumerateDirectories(directory))
        {
            if (File.GetAttributes(child).HasFlag(FileAttributes.ReparsePoint)) continue;
            foreach (var file in EnumerateFilesWithoutReparsePoints(child)) yield return file;
        }
    }
    private static void ValidateEntries(ZipArchive archive)
    {
        if (archive.Entries.Count > MaxEntries) throw new InvalidDataException("The backup contains too many entries.");
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long size = 0;
        foreach (var entry in archive.Entries)
        {
            var path = entry.FullName.Replace('\\', '/');
            if (string.IsNullOrWhiteSpace(path) || path.StartsWith('/') || Path.IsPathRooted(path) || path.Split('/').Any(part => part == "..") || !paths.Add(path) || path.StartsWith("backups/", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The backup contains an unsafe or duplicate path.");
            if (path == ManifestPath) continue;
            size += entry.Length;
            if (size > MaxExpandedBytes) throw new InvalidDataException("The backup is too large to restore safely.");
        }
    }
    private static async Task<string> ComputeHashAsync(string path, CancellationToken cancellationToken) { await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, true); return Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken)); }
    private static bool TryReadMemoryCount(string path, out int count) { try { count = JsonSerializer.Deserialize<List<Memory>>(File.ReadAllText(path), JsonOptions)?.Count ?? 0; return true; } catch { count = 0; return false; } }
    private static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }
    private static void TryDeleteDirectory(string path) { try { if (!string.IsNullOrEmpty(path) && Directory.Exists(path)) Directory.Delete(path, true); } catch { } }
}
