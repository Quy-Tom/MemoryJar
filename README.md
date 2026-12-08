# Memory Jar

Memory Jar is an offline Windows WPF application for turning real memories into cozy miniature worlds.

## Run from source

Requirements: Windows 10/11 and the .NET 10 SDK.

```powershell
dotnet build MemoryJar.slnx -c Release
dotnet run --project MemoryJar.csproj
```

## Run the portable release

Extract `dist/MemoryJar-v1.0.0-win-x64.zip` and launch `MemoryJar/MemoryJar.exe`.
The package is self-contained for `win-x64`; a separate .NET runtime is not required. It is not an installer.

## Data and privacy

User data is stored outside the repository at `%LocalAppData%\\MemoryJar\\`.
The app is offline and uses versioned JSON persistence with atomic writes and backup recovery. JSON is local data, not encryption.

## Current features

- Memory Room with Sakura, Galaxy, Ocean and Forest jars.
- Memory creation, editing, deletion, search and theme-specific world objects.
- Spirit companions, Time Capsules and Memory Rain.
- Local photo attachments, settings, backups and Connected Jar import/export.
- Centralized animation and cached asset rendering.

Manual desktop verification items and known limitations are tracked in `IMPLEMENTATION_STATUS.md` and `PHASE8_BACKLOG.md`.

## Development files

- `AGENTS.md` — repository development instructions.
- `ASSET_SPEC.md` — asset contracts.
- `.gitignore` — excludes build output, IDE files, local data and generated profiling/package artifacts.
