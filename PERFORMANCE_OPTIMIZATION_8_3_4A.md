# Performance Optimization Report — Phase 8.3.4a

Audit date: 2026-12-08 (Asia/Saigon)

## Repeated regression verification

The current production renderer was measured three times per scenario using
the same isolated fixtures, Release build, five-second warm-up, 30-second
sample, fixed Afternoon period, 30 FPS window settings, muted audio and
deterministic fixture placement. Raw samples are in
`PERFORMANCE_REGRESSION_REPEATS.json`.

| Scenario | CPU median | Working set median | Private median | Render median | Threads / handles median |
|---|---:|---:|---:|---:|---:|
| Galaxy 15 FPS | 2.00% | 324.6 MiB | 248.9 MiB | 14.60 Hz | 22 / 579 |
| Galaxy 30 FPS | 2.86% | 323.9 MiB | 248.3 MiB | 28.52 Hz | 22 / 577 |
| Galaxy 60 FPS | 5.83% | 317.7 MiB | 242.0 MiB | 50.19 Hz | 23 / 577 |
| Sakura 10 memories | 3.80% | 345.5 MiB | 267.4 MiB | 27.66 Hz | 23 / 575 |
| Sakura 500 memories | 12.45% | 363.0 MiB | 289.2 MiB | 21.78 Hz | 24 / 578 |
| Sakura 1,000 memories | 12.53% | 366.1 MiB | 297.1 MiB | 12.72 Hz | 23 / 578 |

The earlier Galaxy 15 FPS result of 4.96% was not reproduced: the three new
runs were 2.00%, 1.94% and 2.13%. This indicates sampling/process variance or
an earlier run-state effect, not a sustained 15 FPS regression. One Galaxy 30
run also produced an anomalous 6.92 Hz render sample; the other two were 29.10
and 28.52 Hz, so the median is retained and the outlier is documented.

Animation and render counters use the same 30-second probe interval as the
CPU/memory samples. They are not startup-only counts.

## Memory attribution

The process working set remains approximately 318–366 MiB while the decoded
active world asset estimate is approximately 38–50 MiB. Source and runtime
evidence do not justify treating the difference as a leak. Likely contributors
include WPF/native bitmap and compositor surfaces, CLR/runtime/assembly memory,
controls and retained application objects, but their individual sizes were not
available in this environment.

| Attribution source | Result |
|---|---|
| Process working/private memory | Measured by bounded process samples above |
| AssetLoader decoded estimate | Measured in Phase 8.3.4 probe; theme-dependent, roughly 38–50 MiB |
| Managed heap / GC heap breakdown | Not Measured; dotnet-counters/trace/gcdump unavailable |
| WPF rendering tier/GPU compositor surfaces | Not Measured; WMI/per-process GPU tooling unavailable |
| Sprite backing references | Source-confirmed cached/frozen crops; byte attribution Not Measured |
| Retained Memory Room resources | Source inspection only; no navigation driver was available |
| MediaPlayer resources | Source inspection only; audio disabled in fixtures |

Memory Room idle, active world, return-to-room, minimized/restored, repeated
theme switching and repeated period switching were not independently measured
by this script. No leak is claimed from their absence.

## Retained-rendering prototype

An isolated `--retained-prototype` switch was added for Sakura only. It builds
frozen `DrawingGroup` surfaces for each period and separates pre-object static
layers from post-object foreground while leaving animated layers, memories,
capsules, glass and hit testing in the existing path. The prototype is
reversible and disabled by default in production.

Prototype results:

| Sakura memories | CPU | Working set | Private | Render rate |
|---:|---:|---:|---:|---:|
| 10 | 3.26% | 409.9 MiB | 328.6 MiB | 29.19 Hz |
| 500 | 11.46% | 419.6 MiB | 343.8 MiB | 24.48 Hz |
| 1,000 | 13.75% | 435.6 MiB | 361.8 MiB | 15.34 Hz |

The prototype fails acceptance because it substantially increases decoded
residency/working set and does not improve CPU or 1,000-memory rendering. It
is therefore rejected for production and will not be extended to Galaxy,
Ocean or Forest. The existing renderer remains the production path.

## Large-memory and lifecycle findings

The accepted per-memory descriptor cache remains active. It rebuilds only when
theme, memory data, drag position or render dimensions change; ordinary
animation ticks reuse it. No visible-memory cap, placement migration or growth
change was introduced.

AssetLoader retains active/fallback assets and trims inactive assets through its
existing theme/period lifecycle. No forced GC or working-set trimming was used.
The profiling suite terminated its processes and removed temporary fixtures.

## Limitations and remaining work

- Managed/native/WPF/compositor attribution requires ETW/.NET diagnostic tools.
- Navigation, minimize/restore and theme/period switching need a bounded UI
  driver for independent lifecycle measurements.
- Manual visual comparison, DPI behavior, crossfade, mouse hit testing and
  interaction verification remain unverified.
- The 1,000-memory world remains around 12–13% CPU and 12–13 FPS median; a
  future spatial/hit-test strategy would require a separate phase.
