# Performance Optimization Report — Phase 8.3.2

Audit date: 2026-12-08 (Asia/Saigon)

## Scope

This phase adds safe profiling infrastructure and low-risk runtime changes. It
does not change artwork, audio content, UI design, persistent user data or the
world rendering pipeline.

## Implemented changes

- Added `RuntimeOptions` with optional `--data-root`, `--profile-output` and
  `--profile-theme` arguments. Without `--data-root`, production continues to
  use `%LocalAppData%/MemoryJar`.
- Routed `AppServices.DataRoot` through repositories, settings, photos,
  backups, sharing and capsule services.
- Added an opt-in `RuntimePerformanceProbe` for animation callback and world
  render counts. It is inactive during normal launches.
- Added `tools/Profile-MemoryJar.ps1`, which creates temporary 3/10/30-jar
  JSON fixtures, disables audio and automatic backups only in those fixtures,
  samples bounded Release processes, writes JSON results and removes the
  fixture root after each run.
- Reset `AnimationClock` elapsed state when pausing/resuming and cap an
  excessive accumulated remainder after a long suspension.
- Cached the frozen world clip geometry across renders.
- Reused world memory/capsule hit regions until collection, theme, drag or
  displayed-size changes require rebuilding them.

## Measured Release baseline

The measurements below used a temporary 10-jar fixture, 5-second warm-up,
30-second steady-state sample and no debugger. CPU is normalized by the eight
logical processors visible to the shell. Memory is process working set/private
bytes. Callback/render rates come from the opt-in runtime probe.

| Scenario | Startup | CPU avg / median / peak | Working set median | Private median | Callback / render rate |
|---|---:|---:|---:|---:|---:|
| Sakura 30 FPS | 1101 ms | 3.32 / 3 / 12% | 348.3 MiB | 269.0 MiB | 29.17 / 29.17 Hz |
| Galaxy 30 FPS | 969 ms | 3.03 / 3 / 5% | 323.1 MiB | 247.8 MiB | 29.24 / 29.24 Hz |
| Ocean 30 FPS | 993 ms | 3.88 / 4 / 9% | 337.2 MiB | 263.7 MiB | 29.18 / 29.21 Hz |
| Forest 30 FPS | 979 ms | 2.96 / 3 / 7% | 344.4 MiB | 269.2 MiB | 29.18 / 29.18 Hz |
| Galaxy 15 FPS | 957 ms | 1.84 / 2 / 5% | 322.4 MiB | 247.0 MiB | 14.68 / 14.68 Hz |
| Galaxy 60 FPS | 991 ms | 5.78 / 6 / 9% | 317.3 MiB | 242.8 MiB | 58.34 / 58.34 Hz |

Maximum sampled threads were 22–24 and maximum handles were 574–629. The
complete raw results are in `PERFORMANCE_BASELINE.json`.

## Before/after interpretation

A directly paired before/after run with identical isolated fixtures was not
available: Phase 8.3.1 used existing three-jar local data and shorter samples,
while this phase uses disposable 10-jar fixtures and 30-second samples.
Therefore no percentage improvement is claimed. This is the authoritative
post-change baseline for future comparisons.

The measured callback rates track the configured 15/30/60 FPS targets. The
hit-region and clip-geometry changes are source-confirmed low-risk allocation
reductions; individual allocation savings were not measured because
`dotnet-counters`, `dotnet-trace` and `dotnet-gcdump` are unavailable.

## Not measured / not automated

- Per-process GPU utilization and WPF rendering tier: Not Measured.
- Managed allocation rate and GC pauses: Not Measured.
- Minimized/restored CPU comparison: Not Measured by the current script; source
  inspection confirms inactive world callbacks return early and the existing
  minimized pause path remains in place.
- Repeated navigation, period switching, photo loading, audio-enabled runs,
  large collections and manual DPI/desktop visual behavior: Not Measured.
- No manual desktop performance session was performed.

## Resource lifecycle result

Each profiling process was closed after sampling, temporary fixture roots were
removed, and no profiling `MemoryJar` process remained after the completed
suite. Normal application persistence remains asynchronous; profiling output is
opt-in and does not write into the production data root.

## Follow-up recommendations

1. Add an injectable minimize/restore driver for repeatable inactive-window
   measurements.
2. Capture ETW/.NET counters on a machine with the profiling tools installed.
3. Revisit static layer composition only after measured GPU/CPU evidence and
   hit-testing regression coverage are available.
