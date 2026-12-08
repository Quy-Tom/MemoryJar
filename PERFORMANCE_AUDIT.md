# Performance Audit — Phase 8.3.1

Audit date: 2026-12-08 (Asia/Saigon)

This phase is audit-only. No optimization, artwork, UI, audio or behavior
changes were made.

## Test environment and method

- OS/runtime target: Windows WPF, .NET 10 target (`net10.0-windows`).
- Hardware context supplied by `AGENTS.md`: Intel Core i5-1135G7 with
  integrated graphics.
- Logical processors visible to the shell: 8.
- Installed SDK reported by `dotnet --version`: 11.0.100.
- Build configuration: Release, `dotnet build MemoryJar.csproj -c Release
  --no-restore`.
- Release build result: passed with 0 warnings and 0 errors; measured command
  elapsed time was approximately 6.61 seconds.
- `dotnet-counters`, `dotnet-trace` and `dotnet-gcdump` were not available in
  the environment. WMI hardware queries were denied.
- Initial audit runs were blocked because `AppServices.DataRoot` is hard-coded
  to `%LocalAppData%/MemoryJar`. The user subsequently authorized that existing
  root as test data, so bounded Release measurements were run against it. The
  original `settings.json` text was snapshotted and restored after every FPS
  and audio run; automatic backups were disabled in the fixture.

Measurements below distinguish actual process samples from scenarios that were
not exercised.

## Runtime baseline

| Scenario | Startup | CPU | Private/working memory | Managed allocations | GPU/FPS/frame time | Threads/handles | Disk I/O |
|---|---|---|---|---|---|---|---|
| Memory Room idle | 3.70 s cold / 0.93–1.00 s warm | 6.60% avg baseline | 235.8–256.7 MiB WS / 159.5–175.0 MiB private | Not Measured | Not Measured | Not Measured |
| Sakura, Galaxy, Ocean, Forest | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured |
| 15/30/60 FPS | 0.93–1.00 s warm | 3.87–4.34% avg | 216.8–228.3 MiB WS / 145.3–153.0 MiB private | Not Measured | Not Measured | Not Measured |
| Repeated world switching | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured |
| Repeated period switching | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured |
| Minimize/restore | Not Measured | 2.09% minimized / 2.26% restored | 214.6–226.3 MiB WS / 142.7–150.8 MiB private | Not Measured | Not Measured | Not Measured |
| Audio on/off | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured |
| Editor/photo loading | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured |
| Large memory/jar collection | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured | Not Measured |

No application or test process remained running after the audit commands.

## Measured Release runtime results

These are bounded process samples on the existing three-jar fixture, with no
debugger attached. CPU is process `TotalProcessorTime` delta normalized by the
eight visible logical processors. Memory is `Process.WorkingSet64` and
`PrivateMemorySize64`. Startup is process launch to a non-zero WPF main-window
handle. The first cold-ish run took 3,701 ms; subsequent warm runs took
929–1,002 ms.

| Run | Sampling | Startup | CPU average / peak | Working set | Private memory | Threads | Handles |
|---|---:|---:|---:|---:|---:|---:|---:|
| Baseline idle, 60 FPS setting | 10 s / 40 samples | 3,701 ms | 6.60% / 111.00% | 235.8–256.7 MiB | 159.5–175.0 MiB | up to 129 | up to 1,074 |
| 15 FPS | 6 s / 24 samples | 1,002 ms | 4.34% / 58.57% | 219.3–228.3 MiB | 147.2–153.0 MiB | Not sampled | Not sampled |
| 30 FPS | 6 s / 24 samples | 929 ms | 3.87% / 53.99% | 216.8–225.9 MiB | 145.3–151.2 MiB | Not sampled | Not sampled |
| 60 FPS | 6 s / 24 samples | 932 ms | 4.33% / 55.37% | 217.6–226.8 MiB | 146.3–152.5 MiB | Not sampled | Not sampled |
| Minimized | 3 s / 12 samples | already running | 2.09% | 214.6–218.4 MiB | 142.7–146.6 MiB | Not sampled | Not sampled |
| Restored | 3 s / 12 samples | already running | 2.26% | 225.7–226.3 MiB | 150.1–150.8 MiB | Not sampled | Not sampled |

The first baseline peak is a short startup/fixture-loading spike, not a steady
state FPS cost. The minimized sample shows no obvious working-set growth and
the renderer's source path pauses `AnimationClock` when minimized. The short
audio toggle runs showed overlapping idle CPU/memory ranges and did not prove an
audio cost because no active theme/audio transition was automated; audio cost
is therefore **Not Measured**.

The Windows GPU Engine counter was queryable once and returned approximately
0.92% aggregate utilization during the minimize/restore run, but it was not
reliably attributable to this process. Per-process GPU usage and actual WPF
render FPS/frame duration remain **Not Measured**.

## Source-confirmed rendering findings

### Animation and redraw

- `AnimationClock` subscribes once to `CompositionTarget.Rendering`, throttles
  callbacks to the configured 15/30/60 FPS interval, and publishes one shared
  event. It does not create a timer per sprite or memory.
- Each active `SakuraJarWorldControl` subscribes on `Loaded` and unsubscribes
  on `Unloaded`. The callback advances Spirit behavior and calls
  `InvalidateVisual()` once per clock callback.
- `OnRender` redraws the complete clipped 1600×900 world, including every
  full-canvas layer and every memory/capsule. Static layers are not retained in
  a composed bitmap. This is the primary suspected CPU/GPU bottleneck at 60
  FPS or with multiple active world controls.
- `OnRender` creates a `RectangleGeometry` for clipping. Ocean focus glows and
  Sakura firefly effects create/freeze brushes during rendering. These are
  bounded but recurring allocations and should be measured before changing.
- Hit-region lists are cleared and rebuilt every render. This is linear in the
  number of memories/capsules and is likely acceptable for small collections,
  but a large collection may increase UI-thread work.

### Bitmap and sprite resources

- `AssetLoader` uses `BitmapCacheOption.OnLoad`, freezes decoded images, caches
  successful and failed loads, and never decodes from disk on each frame.
- `CroppedBitmap` frame crops are cached by `(path, frame)` and frozen. Theme
  switching clears frame crops and trims asset paths through `TrimExcept`.
- Full-canvas layers are drawn directly to `WorldRect` with nearest-neighbor
  scaling. The renderer does not configure `DecodePixelWidth` or
  `DecodePixelHeight`, so there is no intentional source downsampling.
- The entire source PNG inventory is 166 files. Compressed PNG size is about
  19.0 MiB; an upper-bound decode estimate from PNG dimensions/color channels
  is about 587.9 MiB if every asset were resident simultaneously. This is not
  a measured process working set.
- One 1600×900 layer at four decoded bytes per pixel is approximately 5.49 MiB.
  A rough twelve-layer base/active-transition residency upper bound is about
  65.9 MiB before sprites, WPF surfaces, audio and managed objects. Actual
  residency depends on which paths are requested and WPF bitmap formats.
- `ActiveAssetPaths()` retains base theme assets plus current and transition
  period paths. `TrimExcept` runs on theme/period changes and after a period
  transition. No per-frame disk loading was found.

### Rendering tier and DPI

- WPF rendering tier, GPU usage and compositor behavior: **Not Measured**;
  WMI access and runtime diagnostic tools were unavailable.
- `WorldRect()` preserves the 1600:900 aspect ratio and centers the world.
  The control sets `NearestNeighbor`, `SnapsToDevicePixels` and layout rounding.
- DPI-specific visual quality at 100%, 125% and 150%: **Not Measured**.

## Resource lifecycle findings

- `AnimationClock` is disposed from `App.OnExit`; world controls unsubscribe
  when unloaded. This is source-confirmed, not runtime leak-tested.
- `AudioService` stops/closes music, ambience and effect `MediaPlayer`s and
  clears effect players on dispose. Its fade `DispatcherTimer` is stopped but
  not explicitly disposed; `DispatcherTimer` has no IDisposable contract.
- `AudioService` limits concurrent effects to four players and reuses idle
  players. Theme transitions remove/re-add the fade tick handler.
- `JsonFileStore.OperationGate` is a process-lifetime `SemaphoreSlim` and is
  not disposed. This is low impact at process exit but is a lifecycle finding.
- No `DispatcherTimer`, `Task.Run` loop or background service was found in the
  world renderer. Audio fading is the only identified recurring dispatcher
  timer.
- Navigation uses one main window and one world control in the inspected XAML;
  no retained-view collection was found. Runtime heap confirmation: **Not
  Measured**.

## Data, storage and photo findings

- Startup enumerates every `jar.json` recursively, deserializes each file, may
  migrate shelf positions, ensure Spirits and run an automatic backup. This is
  sequential async I/O and is the most likely startup bottleneck as jar count
  grows.
- Opening a jar loads its memories and capsules asynchronously. The Memories
  destination loads memories for every jar sequentially.
- Memory search/filtering uses in-memory LINQ over the loaded collection. It is
  O(n) per refresh and has no index; suitable for normal journal sizes but a
  large collection should be measured.
- JSON writes are atomic and serialized through one global `OperationGate`.
  Memory saves also load world state before saving it, adding a second read.
- Photo attachments are copied asynchronously, but selected/displayed photos
  use normal WPF image loading and no dedicated thumbnail cache was found.
  Full photo decode cost is therefore a suspected memory/UI bottleneck.
- Backup and sharing read/archive complete selected data and media. Their peak
  memory is proportional to archive contents; no benchmark was run.
- Source inspection found no `.Result`, `.Wait()` or
  `GetAwaiter().GetResult()` in the inspected application paths.

## Confirmed bottlenecks and suspected bottlenecks

### Confirmed from source

1. Full-world redraw on every active animation callback.
2. Full-canvas bitmap layers are independently drawn each frame rather than
   cached as a static composed surface.
3. Startup and Memories navigation perform sequential multi-file JSON loads.
4. No photo thumbnail cache is present.
5. The application has no supported isolated data-root setting for safe runtime
   benchmarking.

### Suspected and requiring measurement

1. 60 FPS CPU usage from full redraw plus animated sprites.
2. WPF compositor/GPU cost from multiple full-canvas alpha layers and Viewbox
   scaling.
3. Per-frame brush/geometry allocations and GC pressure.
4. Working-set growth after switching themes and period transitions.
5. Full-resolution photo decode cost and retained image sources.
6. Audio MediaPlayer transition cost and native resource retention.
7. Large-memory hit-region rebuild and search refresh cost.

## Recommendations, not implemented

| Priority | Recommendation | Expected impact | Complexity | Regression risk |
|---|---|---|---|---|
| 1 | Add an explicit injectable/CLI-only data root for safe profiling and tests | Enables trustworthy measurements and avoids user-data risk | Low | Low |
| 2 | Capture ETW/.NET counters at 15/30/60 FPS with isolated fixture data | Establishes real CPU, heap, FPS and I/O baselines | Medium | Low |
| 3 | Cache static full-canvas composition per theme/period and invalidate only on state changes | Potentially large CPU/GPU reduction | High | High; layer ordering/hit testing |
| 4 | Bound or reuse per-frame glow brushes/geometries | Lower allocation/GC pressure | Medium | Medium; visual differences |
| 5 | Add bounded photo thumbnail decoding/cache | Lower editor/list memory and decode latency | Medium | Medium; attachment display |
| 6 | Batch/index multi-jar memory loading for Memories screen | Lower navigation latency for large collections | Medium | Medium; persistence ordering |
| 7 | Profile and tune cache retention after measured theme switching | Lower working set | Medium | Medium; transition flashes/fallbacks |

Recommended order is 1 → 2 → 4/5 → 6 → 7 → 3. Do not implement any of
these recommendations as part of this audit.

## Verification classification

- Source inspection: completed for renderer, AnimationClock, AssetLoader,
  persistence, audio lifecycle and disposal paths.
- Automated artifact checks: Release build passed; PNG inventory/decode-size
  calculations completed earlier in the rendering audits.
- Runtime performance counters, FPS, GPU, memory, I/O and stress scenarios:
  **Not Measured** because an isolated data root is unavailable.
- Manual desktop performance and visual verification: **Not Performed**.
