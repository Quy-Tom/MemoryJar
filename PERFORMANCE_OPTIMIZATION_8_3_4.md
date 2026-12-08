# Performance Optimization Report — Phase 8.3.4

Audit date: 2026-12-08 (Asia/Saigon)

## Scope and pre-change capture

The pre-change suite was captured before the rendering changes in
`PERFORMANCE_RENDERING_BEFORE.json`. It used Release builds without a
debugger, isolated fixtures, five seconds of warm-up and 30 seconds of
steady-state sampling. The same suite was repeated after the changes in
`PERFORMANCE_RENDERING_AFTER.json`.

Scenarios were Sakura/Galaxy/Ocean/Forest at 30 FPS, Galaxy at 15/60 FPS, and
Sakura with 10/100/500/1,000 memories. CPU was normalized by eight logical
processors; memory is process working set/private bytes.

## Selected rendering architecture

The renderer remains the existing single `SakuraJarWorldControl` and shared
`AnimationClock` architecture. This phase adds a retained per-memory render
descriptor cache containing the resolved asset, bounds, sprite classification
and frozen focus brush. Animated sprites still calculate their frame from the
central elapsed time and are never flattened into a static bitmap.

Static world layers, terrain, foreground, glass and reflections continue to be
drawn in their existing theme-specific order. No layer was reordered, merged,
downsampled or replaced.

`DrawingVisual`/`DrawingGroup` and `RenderTargetBitmap` were evaluated but not
introduced: the current world mixes period crossfades, animated effects,
interactive hit regions and nearest-neighbor assets. A retained full-world
bitmap would duplicate large 1600x900 decoded surfaces and add invalidation/
hit-testing complexity without a measured GPU bottleneck. The chosen cache
removes repeated object/asset/bounds work while preserving immediate drawing.

## Implemented invalidation rules

- Theme change: clears frame and memory descriptors, trims inactive assets and
  rebuilds the active cache.
- Memory collection change, emotion edit, deletion or creation: rebuilds
  memory descriptors and hit regions.
- Memory drag: marks the affected descriptor and hit region dirty while the
  current normalized position is being tested.
- Render-size/DPI change: rebuilds descriptors and frozen clip geometry.
- Period change/crossfade: preserves animated memory descriptors; period asset
  retention and trimming continue through the existing transition lifecycle.
- Capsule changes: rebuild capsule hit regions without changing memory cache.
- Hover and animation ticks: redraw only; they do not rebuild static memory
  descriptors.
- Reduced motion/inactive state: uses the existing centralized clock and active
  screen gating; no per-object timers were added.

## Bitmap and asset cache policy

World `AssetLoader` and photo `PhotoImageCache` remain separate. World assets
are frozen on load and are retained while active or in a period transition.
Inactive/fallback assets are removed by the existing `TrimExcept` path after
transitions. The opt-in profiling probe now records asset cache hits, misses,
evictions, final entries and estimated decoded bytes. Normal launches do not
write diagnostic output.

The memory descriptor cache is rebuilt once per benchmark process and records
zero misses during steady-state rendering. It does not impose a memory count
limit and does not retain user data beyond the active view's existing memory
objects.

## Before/after results

| Scenario | CPU before → after | WS median before → after | Render Hz before → after |
|---|---:|---:|---:|
| Sakura 30 FPS | 3.15% → 3.34% | 344.7 → 342.5 MiB | 28.87 → 29.16 |
| Galaxy 30 FPS | 3.11% → 3.01% | 323.0 → 322.8 MiB | 29.20 → 29.26 |
| Ocean 30 FPS | 4.08% → 4.10% | 333.3 → 334.2 MiB | 29.19 → 29.25 |
| Forest 30 FPS | 2.81% → 3.04% | 339.7 → 345.7 MiB | 29.18 → 29.18 |
| Galaxy 15 FPS | 1.82% → 4.96% | 323.5 → 323.1 MiB | 14.65 → 14.64 |
| Galaxy 60 FPS | 5.38% → 5.74% | 320.2 → 320.3 MiB | 57.38 → 54.60 |
| Sakura 100 memories | 2.61% → 4.65% | 340.5 → 345.9 MiB | 19.10 → 28.66 |
| Sakura 500 memories | 11.36% → 9.73% | 355.1 → 354.2 MiB | 22.33 → 29.21 |
| Sakura 1,000 memories | 12.24% → 12.19% | 374.0 → 363.7 MiB | 16.29 → 16.01 |

The 500-memory run improved measured CPU and render rate relative to that
pre-change sample, while the 1,000-memory run reduced median working set by
10.3 MiB with essentially unchanged render rate. Normal scenario differences
are within run-to-run variance; no broad percentage improvement is claimed.
The 60 FPS result regressed in this sample and should be treated as a warning,
not hidden by averaging.

## Cache and rebuild measurements

The final after suite recorded one memory-cache rebuild and zero memory-cache
misses for each scenario. At 30 FPS with 10 memories, the cache served roughly
10,400 descriptor hits during the 30-second sample; at 1,000 memories it
served 576,000 hits. Asset cache misses were 16/18/20/21 for Sakura/Galaxy/
Ocean/Forest respectively, with no steady-state evictions. Estimated decoded
asset residency was approximately 49.2/38.5/44.5/49.7 MiB respectively.

These are process-local decoded estimates and exclude WPF compositor/native
overhead. Period/theme switching cache eviction was source-supported but not
automated in this suite.

## Large-memory behavior

The renderer still visits every memory object and retains no visible-memory
cap. Existing placement, collision, growth, hover, drag and click behavior are
unchanged. At 1,000 Sakura memories the measured render rate remains around
16 FPS, so per-object work remains the dominant bottleneck. A future spatial
index or virtualization strategy would require separate hit-testing and visual
regression work and was not introduced here.

## Verification and limitations

- Debug and Release builds passed with 0 warnings/errors.
- Both exact bounded benchmark suites completed; temporary fixtures and test
  processes were cleaned up.
- Source verification covers layer order, nearest-neighbor scaling, fallback,
  clipping, inactive gating and persistence compatibility.
- Manual desktop visual comparison across all themes/periods, DPI resizing,
  mouse interaction, minimized/restored behavior and animated crossfade: NOT
  VERIFIED.
- GPU utilization, WPF render tier, managed allocations and compositor memory:
  NOT MEASURED.
- No artwork, audio, persistent positions or user data were modified.
