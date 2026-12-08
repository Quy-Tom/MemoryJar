using System.Text.Json.Serialization;

namespace MemoryJar.Models;

public enum JarShareMode { EntireJar, SelectedMemories, Gift }

public sealed class GiftMetadata
{
    public string SenderDisplayName { get; set; } = string.Empty;
    public string RecipientDisplayName { get; set; } = string.Empty;
    public string PersonalMessage { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class JarShareOptions
{
    public JarShareMode Mode { get; set; } = JarShareMode.EntireJar;
    public List<Guid> SelectedMemoryIds { get; set; } = [];
    public bool IncludePhotos { get; set; } = true;
    public bool IncludeSpirit { get; set; } = true;
    public bool IncludeOpenedCapsules { get; set; }
    public GiftMetadata? Gift { get; set; }
}

public sealed class JarShareManifest
{
    public int FormatVersion { get; set; } = 1;
    public string AppVersion { get; set; } = "1.0";
    public int DataSchemaVersion { get; set; } = SchemaVersions.Current;
    public DateTime ExportedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid SourceJarId { get; set; }
    public string JarName { get; set; } = string.Empty;
    public JarTheme Theme { get; set; }
    public JarShareMode Mode { get; set; }
    public bool IncludesPhotos { get; set; }
    public bool IncludesSpirit { get; set; }
    public bool IncludesOpenedCapsules { get; set; }
    public GiftMetadata? Gift { get; set; }
    public int MemoryCount { get; set; }
    public int CapsuleCount { get; set; }
    public List<JarShareFileEntry> Files { get; set; } = [];
}

public sealed class JarShareFileEntry
{
    public string Path { get; set; } = string.Empty;
    public long Size { get; set; }
    public string Sha256 { get; set; } = string.Empty;
}

public sealed class JarSharePreview
{
    public string ArchivePath { get; init; } = string.Empty;
    public JarShareManifest Manifest { get; init; } = new();
    public bool IsGift => Manifest.Gift is not null;
    public int AttachmentCount => Manifest.Files.Count(file => file.Path.StartsWith("media/", StringComparison.OrdinalIgnoreCase));
}

public sealed class JarShareImportResult
{
    public required Jar Jar { get; init; }
    public required IReadOnlyList<Memory> Memories { get; init; }
    public required IReadOnlyList<TimeCapsule> Capsules { get; init; }
}
