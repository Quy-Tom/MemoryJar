# Performance Optimization Report — Phase 8.3.3

Audit date: 2026-12-08 (Asia/Saigon)

## Implemented photo/resource changes

- Added `PhotoImageCache`, a centralized frozen `BitmapSource` cache for user
  photos only. World artwork and sprite sheets remain owned by `AssetLoader`.
- Thumbnail requests use `BitmapCacheOption.OnLoad` and decode dimensions;
  the memory detail view requests a 640x480-bounded thumbnail instead of
  binding WPF directly to the original file path.
- Added an explicit full-resolution API for future flows that genuinely need
  the original image; no current detail view requests full resolution.
- Deduplicated concurrent requests for the same path and dimensions.
- Added LRU eviction at 96 entries or approximately 64 MiB decoded pixels,
  whichever limit is reached first. Estimated bytes are
  `PixelWidth * PixelHeight * 4`; this is a decoded-memory estimate, not PNG
  file size.
- Added invalidation after memory attachment replacement/deletion and
  cancellation of obsolete detail-photo requests when selection changes.
- Added graceful handling for missing, unsupported and corrupted image files.
- Cancelled and disposed photo/settings request tokens during application
  shutdown; the cache is disposed with application services.

## Cache limits

| Limit | Value |
|---|---:|
| Maximum entries | 96 |
| Maximum estimated decoded bytes | 64 MiB |
| Detail thumbnail decode request | 640 × 480 bound, aspect preserved by WPF decoder |
| Full-resolution policy | Explicit API only; not used by current UI |

## Large-memory collection benchmark

Release builds were run with temporary isolated fixtures containing three jars,
10/50/100/500/1,000 memories per jar, Sakura selected, 30 FPS, 2-second
warm-up and 5-second steady-state sampling. The selected Sakura jar therefore
rendered the requested collection size. CPU is normalized by eight logical
processors. The raw results are in `PERFORMANCE_LARGE_COLLECTIONS.json`.

| Memories/jar | Startup | CPU avg / median / peak | Working set median | Private median | Render Hz |
|---:|---:|---:|---:|---:|---:|
| 10 | 1795 ms | 3.74 / 2 / 11% | 346.9 MiB | 268.1 MiB | 25.99 |
| 50 | 987 ms | 4.00 / 3 / 15% | 348.2 MiB | 270.3 MiB | 26.39 |
| 100 | 993 ms | 4.63 / 4 / 12% | 352.6 MiB | 275.0 MiB | 26.04 |
| 500 | 983 ms | 10.26 / 9 / 22% | 365.3 MiB | 289.2 MiB | 26.14 |
| 1,000 | 978 ms | 11.05 / 10 / 22% | 379.7 MiB | 308.0 MiB | 17.00 |

The 1,000-memory run shows a measurable rendering-rate drop and increasing
working/private memory. These are observations, not a new limit. The complete
memory collection is loaded and iterated by the renderer; no hard storage or
visible-object cap was introduced.

## Capacity and placement findings

Source inspection confirms there is no hard memory-count limit. New memories
select deterministic predefined ground/edge/air points and test collision
distance and theme exclusions. When all candidate points are exhausted,
`AssignStablePosition` uses its deterministic fallback candidate even if it
cannot satisfy the collision test; it does not reject the memory or create a
new placement zone. Existing persisted positions are not rewritten by this
phase.

World growth remains deterministic and count-based (`Experience = memories.Count`
and the existing UI growth percentage is capped at 100%). Rendering and hit
testing iterate the complete in-memory collection, so their cost grows with
the number of memories.

## Resource lifecycle findings

- Photo cache entries are frozen and detached from file handles through
  `OnLoad`; eviction releases the cache's references naturally.
- Photo selection changes cancel the previous request and only the current
  selected memory can publish its result.
- Memory attachment replacement and deletion invalidate affected cache paths.
- World `AssetLoader`/sprite caches remain unchanged and continue to trim on
  theme/period changes.
- Existing world control unload handlers detach `AnimationClock` callbacks.
- Audio and animation services retain their existing shutdown disposal paths.
- No forced GC, working-set trimming, per-frame photo decoding or permanent
  diagnostic timer was added.

## Before/after status

The Phase 8.3.2 baseline is available in `PERFORMANCE_BASELINE.json`, but a
direct pre-change Phase 8.3.3 run with identical large-memory fixtures was not
captured before code changes. Consequently this report does not claim a
percentage improvement. The collection results above are post-change
measurements, and the Phase 8.3.2 numbers remain the closest comparable
reference for the 10-jar/8-memory scenario.

Photo decode latency, photo preview open/close cycles, memory creation latency,
search/filter latency, repeated navigation, repeated period switching and
minimize/restore were not measured through automated UI interaction. No
production data was used or modified.

## Remaining bottlenecks and regression risks

- Large collections still incur one world draw/hit-test pass per memory; the
  1,000-memory result is the first clear threshold signal.
- The cache's 64 MiB estimate excludes WPF compositor copies and native image
  overhead, so it is a conservative policy rather than an exact process cap.
- Thumbnail decode behavior and detail-photo cancellation need manual desktop
  verification with real PNG/JPEG/WEBP attachments.
- Search/filter and editor/photo scenarios need an automated UI harness before
  optimization claims can be made.
- A future virtualization or spatial-index change would be higher risk because
  it could affect object hit testing and persistent placement; it was not
  attempted in this phase.
