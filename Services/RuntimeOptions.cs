using System.IO;
using MemoryJar.Models;

namespace MemoryJar.Services;

public sealed record RuntimeOptions(string? DataRoot, string? ProfileOutput, JarTheme? ProfileTheme, int ProfileWarmupSeconds, int ProfileSampleSeconds)
{
    public static RuntimeOptions Parse(IReadOnlyList<string> args)
    {
        string? dataRoot = null;
        string? profileOutput = null;
        JarTheme? profileTheme = null;
        var warmupSeconds = 0;
        var sampleSeconds = 0;
        for (var i = 0; i < args.Count; i++)
        {
            var argument = args[i];
            if (argument.Equals("--data-root", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Count)
            {
                dataRoot = args[++i];
            }
            else if (argument.StartsWith("--data-root=", StringComparison.OrdinalIgnoreCase))
            {
                dataRoot = argument[12..];
            }
            else if (argument.Equals("--profile-output", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Count)
            {
                profileOutput = args[++i];
            }
            else if (argument.StartsWith("--profile-output=", StringComparison.OrdinalIgnoreCase))
            {
                profileOutput = argument[17..];
            }
            else if (argument.Equals("--profile-theme", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Count)
            {
                if (Enum.TryParse<JarTheme>(args[++i], true, out var theme)) profileTheme = theme;
            }
            else if (argument.StartsWith("--profile-theme=", StringComparison.OrdinalIgnoreCase))
            {
                if (Enum.TryParse<JarTheme>(argument[16..], true, out var theme)) profileTheme = theme;
            }
            else if (argument.Equals("--profile-warmup-seconds", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Count) _ = int.TryParse(args[++i], out warmupSeconds);
            else if (argument.Equals("--profile-sample-seconds", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Count) _ = int.TryParse(args[++i], out sampleSeconds);
        }

        return new RuntimeOptions(
            string.IsNullOrWhiteSpace(dataRoot) ? null : Path.GetFullPath(dataRoot),
            string.IsNullOrWhiteSpace(profileOutput) ? null : Path.GetFullPath(profileOutput),
            profileTheme, Math.Max(0, warmupSeconds), Math.Max(0, sampleSeconds));
    }
}
