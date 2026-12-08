using System.Text.Json;
using System.Text.Json.Serialization;
using System.IO;
using MemoryJar.Services;

namespace MemoryJar.Data;

public sealed class JsonFileStore
{
    private readonly RuntimePerformanceProbe? _performance;
    public SemaphoreSlim OperationGate { get; } = new(1, 1);
    private readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.General)
    {
        WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonFileStore(RuntimePerformanceProbe? performance = null) => _performance = performance;

    public async Task<T?> LoadAsync<T>(string path, Func<T, bool>? validate = null, CancellationToken cancellationToken = default)
    {
        foreach (var candidate in new[] { path, path + ".bak" })
        {
            try
            {
                if (!File.Exists(candidate)) continue;
                await using var stream = File.OpenRead(candidate);
                var length = stream.Length;
                var value = await JsonSerializer.DeserializeAsync<T>(stream, _options, cancellationToken);
                _performance?.RecordJsonRead(length);
                if (value is not null && (validate is null || validate(value))) return value;
            }
            catch (JsonException) { }
            catch (IOException) { }
        }
        return default;
    }

    public async Task SaveAtomicAsync<T>(string path, T value, CancellationToken cancellationToken = default)
    {
        await OperationGate.WaitAsync(cancellationToken);
        try
        {
        var directory = Path.GetDirectoryName(path) ?? throw new ArgumentException("A directory is required.", nameof(path));
        Directory.CreateDirectory(directory);
        var temp = path + ".tmp";
        var backup = path + ".bak";
        long bytesWritten;
        await using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true))
        {
            await JsonSerializer.SerializeAsync(stream, value, _options, cancellationToken);
            await stream.FlushAsync(cancellationToken);
            bytesWritten = stream.Length;
        }
        _performance?.RecordJsonWrite(bytesWritten);
        if (File.Exists(path)) File.Copy(path, backup, true);
        File.Move(temp, path, true);
        }
        finally { OperationGate.Release(); }
    }
}
