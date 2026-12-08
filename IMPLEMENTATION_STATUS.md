# Implementation status
## Phase 8.3.5 — Data & Storage Optimization
- [x] Captured isolated storage baselines for 3/10/30/100 jars and 10/100/500/1000 memories per jar in `PERFORMANCE_STORAGE_BEFORE.json`.
- [x] Added bounded 16-jar LRU caches for memory and capsule repositories with reload/write/delete invalidation.
- [x] Added cached search fields for Memories filtering without changing search semantics or ordering.
- [x] Added opt-in JSON read/write counters to the profiling infrastructure.
- [x] Changed Connected Jar media export to stream attachments instead of loading every attachment into byte arrays; archive validation and checksums remain intact.
- [x] Captured identical after measurements in `PERFORMANCE_STORAGE_AFTER.json` and documented results in `PERFORMANCE_OPTIMIZATION_8_3_5.md`.
### Phase 8.3.5 verification
- Debug and Release builds: passed with 0 warnings/errors.
- Isolated storage baseline/after suite: completed for all requested jar and memory fixture sizes; processes and temporary roots cleaned up.
- Atomic JSON, backup/recovery, import/export, CRUD restart, concurrent operations and corrupted attachment behavior: source-verified where applicable but dedicated service-level tests NOT VERIFIED.
- No production data, artwork or audio assets changed.

## Phase 8.3.4a — Deep Rendering & Memory Optimization
- [x] Repeated Galaxy 15/30/60 FPS and Sakura 10/500/1000-memory scenarios three times each with identical isolated Release methodology; raw results are in `PERFORMANCE_REGRESSION_REPEATS.json`.
- [x] Investigated the prior Galaxy 15 FPS CPU spike; three-repeat median is 2.00% and does not reproduce the earlier 4.96% result.
- [x] Added an isolated, reversible Sakura `--retained-prototype` DrawingGroup path for measurement only; production remains on the existing renderer.
- [x] Prototype comparison rejected: it increased working set/decoded residency and did not improve CPU or the 1,000-memory render rate.
- [x] Created `PERFORMANCE_RENDERING_PROTOTYPE.json` and `PERFORMANCE_OPTIMIZATION_8_3_4A.md`.
### Phase 8.3.4a verification
- Debug and Release builds: passed with 0 warnings/errors.
- Three-repeat regression suite: passed and medianed; all profiling processes and temporary fixtures were cleaned up.
- Managed/native/WPF compositor attribution, Memory Room/return navigation, minimize/restore, repeated switching and manual visual verification: NOT MEASURED/VERIFIED.
- No persistent user data, artwork or audio content changed.

## Phase 8.3.4 — Rendering & Bitmap Cache Optimization
- [x] Captured reproducible pre-change and after-change Release baselines in `PERFORMANCE_RENDERING_BEFORE.json` and `PERFORMANCE_RENDERING_AFTER.json` using identical isolated scenarios, warm-up and 30-second sampling.
- [x] Added retained per-memory render descriptors for resolved assets, bounds, animated sprite classification and frozen focus brushes.
- [x] Added explicit invalidation for theme, collection, drag, render-size/DPI and capsule changes while keeping animation and hit testing on the centralized architecture.
- [x] Added opt-in AssetLoader cache counters for hits, misses, evictions, entries and estimated decoded bytes.
- [x] Preserved all theme layer ordering, crossfades, nearest-neighbor rendering, persisted positions, placement rules and memory-count behavior.
- [x] Created `PERFORMANCE_OPTIMIZATION_8_3_4.md` with architecture decisions, measurements and limitations.
### Phase 8.3.4 verification
- Debug build: passed with 0 warnings and 0 errors.
- Release build: passed with 0 warnings and 0 errors.
- Pre-change suite: passed for all four themes at 30 FPS, Galaxy at 15/60 FPS and Sakura at 10/100/500/1000 memories, each with 5-second warm-up and 30-second sampling.
- After suite: passed with the same scenarios and methodology; temporary fixtures were removed and no profiling MemoryJar process remained.
- Manual visual/DPI/interaction/minimize verification, GPU/render tier, managed allocations and compositor memory: NOT VERIFIED/MEASURED.

## Phase 8.3.3 — Photo & Resource Optimization
- [x] Added centralized bounded LRU `PhotoImageCache` for local user photos, with 96-entry/64 MiB decoded-byte limits, frozen `OnLoad` images and duplicate-request suppression.
- [x] Memory detail photo loading now uses a bounded thumbnail request; full-resolution loading remains explicit-only and is not used by the current UI.
- [x] Added cancellation for obsolete photo requests, invalidation after attachment replacement/deletion and shutdown disposal for photo/settings request tokens and the cache.
- [x] Extended the isolated profiling script with 10/50/100/500/1000 memories-per-jar fixtures and created `PERFORMANCE_LARGE_COLLECTIONS.json`.
- [x] Created `PERFORMANCE_OPTIMIZATION_8_3_3.md` with cache policy, capacity/placement findings, collection measurements and limitations.
### Phase 8.3.3 verification
- Release build: passed with 0 warnings and 0 errors.
- Large collection benchmark: passed for 10, 50, 100, 500 and 1,000 memories per jar using isolated temporary data, bounded warm-up/sampling and terminated processes.
- No production data or artwork/audio assets were modified.
- Photo decode latency, attachment preview cycles, memory creation/search latency, repeated navigation, minimize/restore and manual desktop photo verification: NOT VERIFIED.
- Direct pre-change Phase 8.3.3 baseline with identical large fixtures: NOT AVAILABLE; no percentage improvement claimed.

## Phase 8.3.2 — Profiling Foundation & Runtime Optimization
- [x] Added optional isolated runtime data-root injection while preserving the production `%LocalAppData%/MemoryJar` default.
- [x] Routed the selected root through application services and persistence-related services; profiling fixtures disable automatic backups and audio only inside the temporary fixture.
- [x] Added `tools/Profile-MemoryJar.ps1` with synthetic 3/10/30-jar fixtures, bounded warm-up/sampling, normalized CPU, memory, threads, handles, startup and runtime animation/render counters.
- [x] Added `PERFORMANCE_BASELINE.json` from 10-jar Release runs for Sakura/Galaxy/Ocean/Forest at 30 FPS and Galaxy at 15/60 FPS.
- [x] Added low-risk AnimationClock elapsed-state protection, cached clip geometry and conditional memory/capsule hit-region rebuilding.
- [x] Created `PERFORMANCE_OPTIMIZATION_8_3_2.md` with measurements, source-confirmed changes and unmeasured limitations.
### Phase 8.3.2 verification
- Debug build: passed with 0 warnings and 0 errors.
- Release build: passed with 0 warnings and 0 errors.
- Bounded profiling smoke: passed with a 3-jar Galaxy fixture; probe emitted animation and world-render rates.
- Full bounded Release suite: passed for 10-jar Sakura/Galaxy/Ocean/Forest at 30 FPS and Galaxy at 15/60 FPS; each used 5 seconds warm-up plus 30 seconds sampling.
- Fixture cleanup and test-process shutdown: completed; no profiling `MemoryJar` process remained after the suite.
- Minimize/restore, GPU, WPF render tier, managed allocations, audio-enabled and manual desktop visual verification: NOT VERIFIED.

## Phase 8.3.1 — Performance Audit & Baseline
- [x] Audited AnimationClock, full-world redraws, invalidation frequency, bitmap/frame caches, period transitions, WPF scaling, audio lifecycle, JSON/photo I/O and navigation resource ownership.
- [x] Created `PERFORMANCE_AUDIT.md` with confirmed source findings, decoded bitmap memory estimates, suspected bottlenecks, recommendations and verification classification.
- [x] Release build completed successfully with 0 warnings and 0 errors.
- [x] No optimization or behavior changes were made.
### Phase 8.3.1 verification
- Release build: passed (`dotnet build MemoryJar.csproj -c Release --no-restore`).
- Asset/decode-size static estimates: completed; not a process working-set measurement.
- Authorized bounded Release runtime measurements completed on the existing three-jar test data: startup, CPU, working set/private memory and minimize/restore recorded in `PERFORMANCE_AUDIT.md`; per-process GPU/FPS frame duration, world-switch stress, photo/editor and large-collection scenarios remain NOT MEASURED.
- Original `settings.json` was restored after FPS/audio runs; target FPS is back to 60, global mute is back to false, and no MemoryJar process remains.
- No application/test process remained running after audit commands.

## Phase 8.1.4 — Forest Atmosphere Integration
- [x] Located and integrated all 24 supplied Forest period PNGs. They had been nested under `Assets/Assets/Worlds/Forest`; they now reside at the contract paths under `Assets/Worlds/Forest/World`.
- [x] Verified 4 period backgrounds and 20 period layers (`ground`, `water`, `midground`, `foreground`, `atmosphere`): all 1600x900; backgrounds RGB opaque and period layers RGBA.
- [x] Preserved registry mapping: background → period world back, atmosphere → period atmosphere with `sunlight_overlay.png` fallback, ground → ground, water → waterfall stream, midground → ancient trees, foreground → vegetation.
- [x] Preserved Forest post-object foreground order, Maple movement/exclusions, memory objects, capsules, environmental effects, normalized positions, independent fallback and cache/crossfade behavior.
- [x] Corrected atmosphere opacity handling so sparse Forest period masks render at authored opacity `1`; the legacy `sunlight_overlay.png` fallback remains `.18`.
### Phase 8.1.4 verification
- Forest asset inventory: passed, 24/24 files present at contract paths, dimensions and PNG color types verified.
- Atmosphere alpha inspection: passed; period alpha means are approximately 9.7–28/255, confirming sparse masks.
- `dotnet build MemoryJar.csproj --no-restore`: passed with 0 warnings and 0 errors.
- Desktop four-period visual verification, DPI checks and manual Maple/memory/capsule interaction: pending.

## Phase 8.1.8 — Atmosphere & Glass Integration
- [x] Verified all 13 replacement PNG paths, 1600×900 dimensions and RGBA alpha channels: shared glass, eight Galaxy/Ocean period atmospheres and four theme reflection layers.
- [x] Re-evaluated sparse alpha masks; Galaxy/Ocean replacement period atmospheres render at authored opacity `1`, while the legacy Ocean underwater-rays fallback remains `.22`.
- [x] Corrected `AssetCatalog.JarGlass` to `Jar/jar_glass_front.png` after verifying the replacement is sparse and not an opaque duplicate rim.
- [x] Enabled the shared glass layer without replacing theme reflections; Ocean's replacement reflection is edge-masked and now renders at authored opacity `1`.
- [x] Preserved terrain, Spirit/memory/capsule positions, movement, animations, fallback behavior, nearest-neighbor rendering and cache lifecycle.
- [x] Updated `WORLD_RENDERING_AUDIT.md` with replacement alpha evidence and corrected opacity decisions.
### Phase 8.1.8 verification
- Replacement inventory: passed, 13/13 present, 1600×900, RGBA.
- Alpha inspection: passed; sparse atmosphere and reflection statistics recorded in the audit.
- `dotnet build --no-restore`: passed with 0 warnings and 0 errors.
- Desktop visual verification of all Galaxy/Ocean periods and Sakura/Forest glass regressions: pending.

## Phase 8.1.7 — World Rendering & Visual Quality Fix
- [x] Audited the shared world renderer, layer order, WorldRect clipping, nearest-neighbor scaling, bitmap cache lifetime, period fallback and animation-clock lifecycle.
- [x] Confirmed the Ocean Morning darkness was caused by a nearly opaque period atmosphere composited at opacity 1; Ocean atmosphere is now rendered at `.22` consistently with its fallback contract.
- [x] Reduced Ocean theme reflection opacity to `.42` to prevent thick bright glass edges while preserving the reflection layer and post-object ordering.
- [x] Documented actual decoded dimensions, alpha statistics, resolved paths, source-quality limitations and the stale missing shared-glass path in `WORLD_RENDERING_AUDIT.md`.
### Phase 8.1.7 verification
- Ocean asset inventory: passed, 20/20 period assets found at 1600×900; backgrounds RGB opaque and period layers RGBA.
- Source inspection: passed for layer order, independent fallback, cache trim, nearest-neighbor setting and no per-frame disk decode.
- `dotnet build --no-restore`: passed with 0 warnings and 0 errors.
- Full 16-combination desktop visual verification, layer-isolation screenshots and DPI checks: NOT VERIFIED.

## Ocean character and memory visibility polish
- [x] Added theme-owned display scales for Ocean assets without changing anchors or persisted normalized positions: Bubbles uses `1.35x`; Ocean memory sprites use `1.35x` for coral objects and `1.45x` for smaller pearl, jellyfish, shell and stone assets.
- [x] Preserved nearest-neighbor frame rendering, cached resources, hit testing and existing Ocean movement paths; enlarged bounds now match the visible interaction target.
- [x] Verified turtle alpha bounds from the supplied sheets before scaling: frames remain 192x192 with transparent margins and authored feet baseline intact.
- [x] Added a subtle Ocean-only focus treatment rather than further enlargement: turquoise radial separation glow plus a crisp offset shadow behind Bubbles and Ocean memory sprites so authored artwork separates from underwater layers.

## Phase 8.1.3 — Ocean Atmosphere Integration
- [x] Integrated the supplied Ocean period set through the existing `WorldThemeRegistry`, `AssetLoader` and centralized `AnimationClock` renderer path.
- [x] Verified all 20 expected resources exist: four 1600x900 period backgrounds plus four RGBA layers (`ground`, `midground`, `foreground`, `atmosphere`) for Morning, Afternoon, Evening and Night.
- [x] Confirmed composition mapping: background selects period `world_back`; atmosphere uses period `atmosphere` with `underwater_light_rays.png` fallback; ground uses `ground` with `seabed.png` fallback; midground uses `midground` with `coral_reef.png` fallback; post-object foreground uses `foreground` with `foreground_decorations.png` fallback.
- [x] Preserved Ocean's post-object foreground order, shared jar glass/reflections, turtle behavior, memories, capsules and environmental animations.
- [x] Corrected atmosphere opacity handling so the legacy Ocean fallback remains `.22`, while authored period RGBA atmosphere layers retain their own alpha. Forest's existing `.18` fallback behavior is preserved.
- [x] Preserved independent missing-layer fallback, period crossfade, active/transitioning asset retention and inactive-theme cache trimming.
### Phase 8.1.3 verification
- Ocean resource inventory: passed, 20/20 files present, dimensions and PNG color types verified.
- Registry/composition source verification: passed for all four mappings and post-object foreground order.
- `dotnet build --no-restore`: passed with 0 warnings and 0 errors.
- Bounded runtime: pending after build; manual period-transition/DPI/desktop visual verification remains unverified.

## Phase 8.1.5 — Memory Room Redesign & Layout Remaster
- [x] Reworked the Memory Room title bar to a responsive two-column Grid: branding expands on the left and window controls remain in an Auto-sized far-right column.
- [x] Added room-scene visual polish without replacing artwork: nearest-neighbor room rendering, deep-plum aspect-ratio fill, and a restrained background treatment behind room-header copy so text is separated from busy artwork.
- [x] Removed the duplicate visible theme subtitle under interactive jars; jar names remain visible once, while theme identity remains available through tooltip/metadata.
- [x] Formalized deterministic shelf slots with explicit visible-bottom baselines in `ShelfLayout`; existing persisted page/slot values remain unchanged and automatic placement remains in use.
- [x] Created `MEMORY_ROOM_REMASTER_SPEC.md` with exact assets, canvas/alpha requirements, layer order, slot coordinates, baselines, thumbnail anchors, exclusions and responsive rules for future artwork.
- [x] Integrated the supplied composite-room notes: left shelf baselines are 550px, lower right shelf baselines are 635px, slots are centered to avoid the flower pot/right edge, and the lantern overlay is aligned to center `(838,265)`.
- [x] Centered the transparent jar hit areas, retained 150x168 uniform thumbnail display with transparent-padding cropping, nearest-neighbor scaling and one visible jar name per item.
### Phase 8.1.5 verification
- `dotnet build --no-restore`: passed with 0 warnings and 0 errors.
- Bounded startup: passed for 5 seconds; process terminated cleanly with no repository `MemoryJar` process remaining.
- Source verification: existing room assets remain 1600×900 composition layers, shelf coordinates remain normalized and persisted slot/page data is not migrated.
- Manual visual verification at four resolutions, 100/125/150% DPI, window controls, shelf baseline contact, drag/open distinction, share/import/settings and navigation: NOT VERIFIED.
- Source verification: `Assets/ROOM_INTEGRATION_NOTES.txt` was read; `room_back_wall.png` is the composite artwork and `room_shelves.png` is intentionally transparent. Runtime coordinates and lantern top-left `(710,137)` match the supplied notes.

## Phase 8.1.2 — Galaxy Atmosphere Integration
- [x] Integrated all 16 supplied Galaxy period PNGs through the existing optional period-layer registry and shared renderer: four opaque 1600×900 backgrounds plus Morning/Afternoon/Evening/Night ground, atmosphere and foreground layers.
- [x] Corrected Galaxy period composition so `atmosphere.png` replaces the nebula midground, `ground.png` replaces `world_islands.png`, and `foreground.png` replaces `crystals.png` before Spirit, effects, memories and capsules. The base nebula/islands/crystals remain independent fallbacks.
- [x] Preserved Galaxy pre-object foreground order (`ForegroundAfterObjects = false`), nearest-neighbor rendering, cached/frozen images, crossfade lifecycle, Spirit behavior, memory/capsule positions and all base artwork.
- [x] Verified exact resource path generation, 1600×900 dimensions, opaque background alpha and transparent period-layer alpha for all supplied files.
### Phase 8.1.2 verification
- Galaxy period asset audit smoke: passed all 16 files, dimensions and alpha contract.
- Registry/composition smoke: passed four period registrations, Galaxy nebula/islands/crystals mapping and pre-object foreground contract.
- `dotnet build --no-restore`: passed with 0 warnings and 0 errors.
- Bounded startup: passed; process was terminated cleanly with no repository `MemoryJar` process remaining.
- Manual visual crossfade, DPI alignment, cache pressure and desktop interaction verification: NOT VERIFIED; remaining UI/movement issues remain in `PHASE8_BACKLOG.md`.

## Create Jar theme gallery scrolling fix
- [x] Wrapped the horizontal theme gallery in a bounded horizontal `ScrollViewer` with hidden scrollbar, WPF horizontal panning and mouse drag scrolling; dragging across cards browses themes while a normal click still selects a card.
- `dotnet build --no-restore`: passed with 0 warnings and 0 errors.

## Phase 8.1.2b — Theme-aware Memory Editor Fix
- [x] Corrected the Memory Room generated jar template so Galaxy/Ocean/Forest subtitles and tooltips are rebound to each `JarShelfItem.ThemeDisplayName` after `ItemsControl` containers are materialized; Sakura is no longer displayed under every thumbnail.
- [x] Added theme-owned object display names, asset paths, object types, anchors, scales and edge-placement metadata to `WorldThemeRegistry` for all 28 theme/emotion combinations.
- [x] Memory editor previews now use the owning jar theme for both new and existing memories; emotion changes notify the preview label and cached image control immediately.
- [x] Added direct XAML bindings from the editor to `Editor.Theme` and an explicit `EmotionOptionTemplate`; the preview and collapsed ComboBox no longer depend on early code-behind visual-tree discovery.
- [x] Fixed the WPF startup regression caused by combining `DisplayMemberPath` with `ItemTemplate`; the emotion ComboBox now uses only the explicit label template.
- [x] Removed the hardcoded Sakura object label switch from `MemoryDraftViewModel` and the duplicated theme/emotion object mapping from `MemoryRepository`.
- [x] Fixed the custom emotion ComboBox collapsed selection/dropdown template to render `EmotionOption.Label` instead of the raw object representation.
- [x] Replaced Sakura-specific editor wording with neutral world wording and retained scrollable dialog content.
- [x] Persistence inspection confirmed existing `VisualObject` values are not silently rewritten during load; renderer/object definitions resolve from owning jar theme and emotion. Existing invalid-position repair remains unchanged and only applies to invalid coordinates.
- [x] Edge placement now comes from registry metadata, including Sakura crystal droplets and Forest dewdrops, rather than persisted object-type values.
### Phase 8.1.2b verification
- Isolated regression harness: passed all 28 theme/emotion combinations, registry labels/assets, preview labels and first valid placement point for Sakura, Galaxy, Ocean and Forest.
- `dotnet build --no-restore`: passed with 0 warnings and 0 errors.
- Bounded startup after the ComboBox fix: passed; the app remained alive for 5 seconds and was terminated cleanly.
- Manual Galaxy editor visual verification, ComboBox popup appearance, dialog clipping/scrolling and editing an existing memory from the desktop Memories screen: NOT VERIFIED.

## Phase 8.1.2a — Multi-world rendering and movement fix
- [x] Made active world title, description, empty-state message, room card subtitle and growth text resolve from `WorldThemeRegistry`/the active jar instead of Sakura-only strings.
- [x] Corrected Galaxy Luna waypoints to a single connected lower-middle island and added walk-group selection plus sampled segment validation in `SpiritBehaviorController`.
- [x] Added connected movement groups for Sakura, Ocean and Forest; Forest segments are checked against its authored exclusion rectangles, while aquatic movement remains unrestricted within its existing path.
- [x] Removed the duplicate lower-left world-time HUD; the title bar is now the only world-time indicator.
- [x] Converted the Sakura title bar composition to a responsive three-column Grid with star-sized identity content and an auto-sized right action/window-control column.
- [x] Audited Galaxy source/display data: backgrounds are 1600×900, cat sheet is 1536×192 RGBA, nearest-neighbor remains active and visible cat size is affected by transparent sprite margins rather than source upscaling.
### Phase 8.1.2a verification
- Isolated smoke harness: passed theme identity for all four themes, 120 movement updates for each theme, world-bound checks and Luna remaining within its connected Galaxy island group.
- `dotnet build --no-restore`: passed with 0 warnings and 0 errors.
- Bounded startup: passed; the repository executable remained alive during the bounded run and was terminated cleanly with no repository `MemoryJar` process remaining.
- Sakura/Ocean/Forest continuous terrain, visual title-bar alignment, DPI resizing, desktop hit testing and persisted-data restart behavior: NOT VERIFIED manually.

## UI polish follow-up — Memory Room, Sakura HUD and dialogs
- [x] Corrected the capsule DatePicker popup sizing: the calendar now reserves a full 286×264 surface with fixed day-cell dimensions so the month grid is not clipped or reduced to a single visible day.
- [x] Replaced the WPF default calendar-day template with an explicit content presenter that preserves the dark date foreground against the cream calendar background, including hover, selected and today states.
- [x] Limited Share jar, Import jar and Settings controls to the Memory Room surface; they no longer appear over an open jar world.
- [x] Replaced the hardcoded Sakura header time with a live `World: Morning/Afternoon/Evening/Night` label, including the paused-time state.
- [x] Renamed Memory Rain actions to “Visit random memory” consistently in the Sakura HUD and Memory Rain dialog.
- [x] Increased contrast for Settings status text and strengthened DatePicker calendar navigation/day-button colors for the cream capsule editor.
- [x] Restyled the Spirit Profile trigger and panel with a Sakura plum, cream, pink and gold palette, clearer hierarchy and a less dashboard-like layout.
### UI polish verification
- `dotnet build --no-restore`: passed with 0 warnings and 0 errors.
- Manual desktop verification of control visibility, DatePicker popup rendering and Spirit Profile interaction: NOT VERIFIED in this environment; the popup sizing and styling are source/build verified.

## Phase 8.1.1a — Sakura Atmosphere Integration
- [x] Integrated the supplied 16 Sakura period assets through the existing period-layer resolver: four opaque period backgrounds plus Morning/Afternoon/Evening/Night ground, midground/tree and pond-water layers.
- [x] Verified all exact resource paths, 1600×900 dimensions, RGB background format, RGBA alpha/partial-alpha depth layers and file inventory. Base artwork remains the independent fallback for unsupplied water, foreground, atmosphere and reflection variants.
- [x] Preserved Sakura pond-water separation, pond-ripple registration, memory normalized positions and Spirit state behavior. Valid period backgrounds suppress the legacy Sakura overlay to prevent duplicated tinting.
- [x] Added transition-completion cache trimming so inactive period full-world images are released while active/transitioning images and failed-load sentinels remain safe.
- [x] Updated `ASSET_AUDIT.md` with the current 106-PNG inventory and Sakura period asset details.
### Phase 8.1.1a verification
- Static asset inspection: passed for all 16 Sakura files; dimensions, pixel formats, alpha behavior and exact paths match the atmosphere contract.
- Period contract smoke: passed for all four period paths, independent fallback registrations, Disabled/Fixed/Follow-local logic and period-layer count.
- `dotnet build`: passed with 0 warnings and 0 errors.
- Bounded startup: passed; process terminated cleanly with no `MemoryJar` process remaining.
- Visual layer registration, crossfade appearance, DPI alignment, hit testing, cache memory pressure and manual Spirit/memory interaction: NOT VERIFIED in desktop testing.
## Phase 8.1.0b — Dynamic World Atmosphere 2.0
- [x] Added optional period-specific background and layer contracts to `WorldLayerDefinition`/`WorldThemeDefinition` for Sakura, Galaxy, Ocean and Forest. Base assets remain independent fallbacks and no period assets are required at startup.
- [x] Separated Sakura pond water from the overloaded foreground slot and added explicit pre-object/post-object foreground timing while preserving existing visual order and normalized coordinates.
- [x] Reused `WorldTimeService` boundaries and modes. Disabled mode now keeps stable base artwork; local boundary changes are observed through the centralized AnimationClock and resume path.
- [x] Added reduced-motion-aware `.35s` period crossfades without recreating Spirit controllers, memory/capsule entities or persisted positions.
- [x] Improved asset cache lifecycle: successful inactive period/theme images are trimmed, failed optional paths are retained as sentinels, frozen images remain valid for active callers, and theme sprite crop caches are cleared on theme changes.
- [x] Corrected Galaxy shooting-star frame configuration to 12 frames at 8 FPS, matching the actual 1536×128 asset.
- [x] Created `ATMOSPHERE_ASSET_SPEC.md` and updated `REMASTERED_ASSET_SPEC.md`, `RENDERING_CONTEXT.md` and `PHASE8_BACKLOG.md`.
### Phase 8.1.0b verification
- Existing-asset fallback/build path: passed; no new period assets are present or required for startup.
- `dotnet build`: passed with 0 warnings and 0 errors.
- Isolated atmosphere smoke test: passed all eight time boundaries, Fixed/Disabled modes, four-theme period dictionaries, Sakura pond-layer separation and Galaxy 12-frame/8 FPS shooting-star mapping. Temporary harness and data were removed.
- Cache eviction and position-preservation were source-verified; a dedicated resource-lifetime stress test remains pending.
- Manual visual layer registration, transitions, DPI, interaction hit testing, audio/persistence regression and authored-period artwork behavior: NOT VERIFIED.
## Phase 8.1.0 — Asset Audit & Visual Foundation
- [x] Audited all 90 PNG assets and 18 audio assets without deleting or replacing files; recorded dimensions, decoded pixel format/alpha, file sizes, audio headers, duplicate hashes, missing paths and runtime usage in `ASSET_AUDIT.md`.
- [x] Audited the shared AssetLoader, sprite crop cache, 1600×900 uniform world/room coordinate system, nearest-neighbor scaling, layer order, anchors, placement points, overlays, occlusion and AnimationClock lifecycle.
- [x] Created `REMASTERED_ASSET_SPEC.md` with the Sakura-first replacement contract, exact canvas sizes, alpha/background rules, layer order, anchors, scales, frame layouts, pose requirements, safe margins and runtime constraints for all supported themes.
- [x] Consolidated confirmed findings and outstanding manual verification into `PHASE8_BACKLOG.md`. Free-position jar dragging remains deferred.
- [x] No persistent user data, artwork or runtime architecture was changed; no compatibility code was required.
### Phase 8.1.0 verification
- Static PNG inventory: passed; all 90 files decoded, dimensions and alpha classifications recorded.
- Static audio inventory: passed; all 18 files present; WAV headers are PCM 44.1 kHz mono 16-bit; MP3 WPF compatibility remains covered by the previous Phase 7.1 verification.
- Static source/rendering audit: completed; manual visual and interaction verification remains NOT VERIFIED.
- Build: not required by this documentation-only phase; no source code changed after the previous successful build.
## Phase 7.3 — Connected Jars & Gift a Jar
- [x] Added `JarSharingService` with asynchronous `.memoryjar` ZIP export/import, SHA-256 manifest verification, bounded entry/expanded-size validation, safe relative paths, cancellation support and staging before commit.
- [x] Export supports entire jars, selected memories, optional local photos, optional Spirit data, opened capsules only, and gift metadata. Global settings, other jars, sealed capsules, Memory Rain history, caches and application artwork/audio are excluded.
- [x] Import remaps jar/memory/capsule/Spirit IDs and attachment names, repairs capsule conversion references, assigns the first free shelf slot, disambiguates duplicate names and leaves existing jars untouched.
- [x] Added native Save/Open dialogs, a themed share-options dialog, package preview/confirmation, gift presentation text, and readable error handling. The existing design system and audio hooks remain in use; no new artwork was generated.
- [x] Added `JAR_SHARING_FORMAT.md` and documented that `.memoryjar` is portable JSON data, not encryption.
### Phase 7.3 verification
- Isolated sharing smoke test: passed gift export, selected-memory filtering, photo inclusion, opened-capsule-only filtering, checksum preview, ID remapping, default Spirit restoration and imported attachment persistence; temporary harness and data were removed.
- `dotnet build`: passed with 0 warnings and 0 errors.
- Bounded application startup: passed for 5 seconds; process terminated cleanly and no `MemoryJar` process remained.
- Malicious ZIP traversal, corrupt checksum, unsupported schema/theme, cancellation rollback, native dialog interaction, and desktop gift unwrap: NOT VERIFIED in this environment.
### Phase 8 backlog — Connected jars polish
- Add desktop QA for share-option typography, selected-memory list scrolling, gift presentation layout, large-photo progress/cancellation and native dialog behavior.
- Add dedicated fault-injection coverage for corrupt ZIPs, malicious paths, interrupted import commits and insufficient disk space.
## Phase 7.2 — Backup & Restore
- [x] Added centralized asynchronous `BackupService` using `System.IO.Compression`, `System.Text.Json` and SHA-256 checksums.
- [x] Added `.memorybackup` ZIP manifest format with application/schema versions, counts, file sizes, checksums and backup type.
- [x] Excluded artwork, audio, binaries, caches, temporary/recovery files and previous backup archives; reparse-point directories are not traversed.
- [x] Added manual Backup Now/Restore Backup dialogs, managed history/status, persistent destination, frequency, retention and current data-size settings.
- [x] Added daily/weekly automatic backup scheduling while active with retention cleanup only after successful verified creation.
- [x] Added staged restore validation, traversal/duplicate/size limits, attachment/reference validation, machine-local backup preference preservation, external safety backup and recoverable replacement.
- [x] Coordinated JSON atomic writes with the shared persistence gate and disposed temporary staging/archive resources safely.
- [x] Added `BACKUP_FORMAT.md` documenting the archive contract and non-encryption limitation.
### Phase 7.2 verification
- Isolated smoke test: passed ZIP creation, manifest/checksum verification, attachment inclusion and restore round-trip; also passed restore with a deliberately corrupted current settings file.
- `dotnet clean/build`: passed with 0 warnings and 0 errors.
- Bounded application startup: passed for 5 seconds; process terminated cleanly and no `MemoryJar` process remained.
- Malicious archive traversal/checksum/schema rejection, cancellation, automatic retention, rollback after replacement failure and desktop dialog interaction: NOT VERIFIED in this environment.
### Phase 8 backlog — Backup polish
- Perform desktop QA for native file dialogs, restore preview/readability, cancellation timing, backup history refresh and insufficient-disk-space errors.
- Add broader isolated fault-injection tests for malicious ZIPs, rollback interruption and automatic retention edge cases.
## Phase 7.1 — Audio & Settings
- [x] Added centralized native WPF `AudioService` with background music, environmental ambience and bounded interaction SFX channels.
- [x] Added master/channel volume multiplication, global mute preservation, minimized-window pause behavior and disposal on application exit.
- [x] Added optional audio configuration to all four `WorldThemeDefinition` instances; theme loops switch only when entering a different jar theme and missing resources remain silent.
- [x] Added successful-action sound hooks for jar opening, memory creation, Spirit interaction, Time Capsule opening and Memory Rain.
- [x] Extended the existing Settings panel with four volume sliders, mute, pause-audio-when-minimized, restore-defaults, existing FPS/reduced-motion and world-time controls.
- [x] Added backward-compatible audio fields with safe defaults, immediate volume application and debounced slider persistence.
- [x] Documented the exact audio asset contract and licensing/normalization requirements in `ASSET_SPEC.md`; no placeholder audio was generated.
- [x] Integrated all 18 supplied audio assets as WPF resources and verified WAV metadata plus WPF MediaPlayer opening/duration for all four MP3 theme tracks.
- [x] Verified theme loop configuration, bounded SFX reuse, fade transition path, missing-file handling and cleanup paths without creating temporary extracted files.
### Phase 7.1 verification
- `dotnet clean/build`: passed with 0 warnings and 0 errors.
- Bounded startup with supplied audio resources: passed for 5 seconds; process terminated cleanly and no `MemoryJar` process remained.
- Static async safety scan: no `.Result`, `.Wait()` or `GetAwaiter().GetResult()` calls found.
- Settings/audio desktop interaction, volume sliders, mute restoration, theme switching, actual audible playback, MediaEnded looping and minimized-window pause: NOT VERIFIED in this environment.
- Existing JSON data was not modified by the implementation; settings-only reset does not delete jars, memories or attachments.
### Phase 8 backlog — Audio polish
- Perform human listening QA for seamless loop boundaries, MP3/WAV loudness balance, clipping and licensing provenance.
- Perform desktop audio QA for fade quality, Windows audio device behavior, minimized-window transitions, MediaEnded looping and volume slider persistence.
## Phase 6.3 — Forest Jar
- [x] Registered Forest in the shared `WorldThemeRegistry` and exposed it through the existing Create Jar theme gallery.
- [x] Added Forest-specific placement points, emotion mappings, capsule artwork paths, Fox/Maple spirit configuration and green/amber theme accents.
- [x] Extended the shared layer contract for Forest sunlight and waterfall/stream layers without duplicating renderer or persistence logic.
- [x] Prepared cached AnimationClock tracks for leaves, butterflies and fireflies, plus themed memory and capsule asset loading.
- [x] Documented the complete Forest artwork contract in `ASSET_SPEC.md`; missing assets remain safe and are not procedurally replaced.
- [x] Integrated all 22 supplied Forest assets, including world layers, sunlight, stream/waterfall, foreground vegetation, environmental sheets, Fox sheets, memory objects, capsules and jar thumbnail.
- [x] Verified Forest dimensions, alpha formats, sprite-sheet frame sizes, Fox feet anchors and frame boundaries with the existing nearest-neighbor AssetLoader path.
- [x] Added Forest exclusion zones for the central stream/waterfall and tree-trunk region; foreground vegetation now renders above world objects for authored occlusion.
### Phase 6.3 verification
- `dotnet build`: passed with 0 warnings and 0 errors after Forest asset integration and placement validation changes.
- Static asset inspection: all 22 supplied PNGs were present, dimensions matched the contract, transparent assets decoded as Bgra32, and Fox frame alpha bounds were aligned.
- Bounded application startup: passed for 5 seconds; process terminated cleanly and no `MemoryJar` process remained.
- Static async safety scan: no `.Result`, `.Wait()` or `GetAwaiter().GetResult()` calls found.
- Interactive Forest creation, restart persistence, CRUD, Fox movement, Spirit interactions, Time Capsules, Memory Rain and four-theme switching: NOT VERIFIED in this environment.
### Phase 8 backlog — Forest visual polish
- Perform final desktop visual review of Forest layer alignment, stream/waterfall occlusion and sunlight intensity at supported DPI/window sizes.
- Confirm Fox authored action timing and tail movement during live Spirit state transitions; static frame alignment passed.
## Phase 6.2 — Ocean Jar
- [x] Registered Ocean in the shared WorldThemeRegistry with underwater layers, placement points, emotion mappings, capsule paths, aquatic spirit configuration and animation contracts.
- [x] Added Ocean to the Create Jar theme gallery and theme-aware persistence path without duplicating screens or business logic.
- [x] Added Sea Turtle/Bubbles identity defaults and aquatic Swim/Rest FSM states using the shared SpiritBehaviorController.
- [x] Added Ocean-specific memory mappings and seabed/swimming/reef placement validation using the existing collision and coordinate persistence.
- [x] Added asset-driven Ocean environmental configuration for bubbles, fish and jellyfish with cached frame support; missing artwork is skipped safely.
- [x] Documented exact Ocean layer, sprite, memory object, capsule and turtle asset requirements in ASSET_SPEC.md.
- [x] Integrated all 21 supplied Ocean assets, including light rays, foreground occlusion, bubbles, fish, jellyfish, Turtle sheets, memory objects, capsules and jar thumbnail.
- [x] Verified supplied dimensions, Bgra32 alpha formats, sprite-sheet frame sizes and Turtle feet-anchor bounds with the existing nearest-neighbor AssetLoader path.
- [x] Added subtle underwater light-ray opacity and a third cached animation track for jellyfish while preserving the centralized AnimationClock.
### Phase 6.2 verification
- Final dotnet clean/build: passed with 0 warnings and 0 errors.
- Bounded launch: passed; executable remained alive for 5 seconds and was then terminated cleanly.
- dotnet clean/build: passed with 0 warnings and 0 errors.
- Final process check: no `MemoryJar` process remained after termination; no blocking synchronous async calls were found by static scan.
- Static asset inspection: all 21 supplied PNGs were present, dimensions matched the contract, and transparent assets decoded as Bgra32 with non-empty alpha content.
- Interactive theme selection, Ocean restart persistence, Ocean CRUD, Turtle movement, Spirit interactions, Time Capsules, Memory Rain and switching between all themes: NOT VERIFIED in this environment.
- Static/runtime asset verification passed; actual visual inspection of all Ocean layers and desktop hit testing remains unverified here.
### Phase 8 backlog — Ocean visual polish
- Perform final visual alignment review after authored Ocean layers and turtle artwork are supplied.
- Review Turtle action-sheet frame 7: its opaque silhouette begins around source y=5 while other action frames begin around y=29-30; confirm whether this is intentional artwork or needs correction.
- Review underwater light-ray intensity and foreground decoration occlusion on multiple DPI/window sizes during desktop visual QA.
## Phase 6.1 — Multi-World Architecture & Galaxy Jar
- [x] Added a reusable WorldThemeDefinition and WorldThemeRegistry for Sakura and Galaxy configuration: layers, thumbnails, memory mappings, placement points, spirit configuration, environmental animation contract, capsule artwork and accent colors.
- [x] Refactored memory emotion mapping and normalized placement validation to use the active jar theme while preserving existing Sakura JSON data and valid coordinates.
- [x] Added Galaxy theme selection to the Create Jar flow with name customization, thumbnail gallery, descriptions, and automatic shelf-slot assignment.
- [x] Added Galaxy-specific Spirit identity defaults (Cat, Luna) and theme-aware movement configuration without changing existing Sakura Rabbit spirits.
- [x] Updated the shared world renderer and memory preview to consume theme definitions, cache configured sprite animators, select theme capsule art, and skip missing Galaxy assets safely.
- [x] Documented the complete Galaxy artwork contract in ASSET_SPEC.md.
### Phase 6.1 verification

- Documentation correction: the 19 Galaxy PNGs are now supplied in Assets and integrated; the earlier missing-art note applies only to the pre-integration state.

- Integrated all 19 supplied Galaxy PNG assets using the existing cached AssetLoader and centralized AnimationClock configuration.
- Verified Galaxy layer order, dimensions, alpha formats, cat sheet frame cropping, transparent frame boundaries and feet-anchor alignment.
- Galaxy ground and Time Capsule placement use predefined floating-island points; airborne emotions use the documented open-cosmic points. Existing valid normalized coordinates remain unchanged.
- Recorded the one-pixel cat silhouette bottom variation (y=167 versus y=168) and the need for final visual island-surface review in the Phase 8 backlog.
- Final bounded desktop launch and termination passed; executable started for four seconds and no process remained after termination.
- dotnet build: passed with 0 warnings and 0 errors after the multi-world refactor.
- Existing Sakura assets and persistence paths remain registered and are not replaced.
- Static source verification: no blocking synchronous async calls introduced.
- Bounded desktop launch and termination: pending final run after documentation.
- Interactive verification of theme gallery selection, Galaxy jar restart persistence, Galaxy memory CRUD, independent Luna spirit behavior, and missing-art fallback: NOT VERIFIED in this environment.
- Galaxy authored artwork is not currently present in Assets; Galaxy renders a safe dark fallback and skips missing sprites until the documented PNGs are supplied. This is not considered final Galaxy visual art.

## Phase 5 — Time Capsule, Memory Rain & Dynamic World

- [x] Added a versioned `TimeCapsule` model associated with a jar, including title, journal content, optional separate media path, local unlock date, opened timestamp, persistent world position, and duplicate-safe converted-memory ID.
- [x] Added asynchronous per-jar capsule JSON persistence using the existing atomic `JsonFileStore`, validation, backup/recovery behavior, and separate media files.
- [x] Added the themed Time Capsules destination, create editor, future-date validation, sealed/unlocked status, open-to-memory conversion, photo selection, and confirmed deletion.
- [x] Added optional Memory Rain selection with age, exclusion, last-resurfaced, and daily automatic limit rules. Manual access is available from the Sakura world; automatic resurfacing is attempted once at startup when safe.
- [x] Added persistent Memory Rain resurfacing metadata to `Memory` without changing existing JSON fields or coordinates.
- [x] Added `WorldTimeService` with injectable local-time provider and Morning, Afternoon, Evening, and Night boundaries. Settings support local time, fixed period, disabled visual timing, FPS, and reduced motion.
- [x] Added a minimal Sakura world-period HUD badge and settings panel. Existing artwork is preserved when optional time-specific lighting assets are unavailable.
- [x] Documented exact optional capsule, Memory Rain, and period-lighting artwork contracts in `ASSET_SPEC.md`.

### Phase 5 verification

- Improved the capsule unlock DatePicker contrast: readable cream field, dark text, themed calendar popup, selected-day, hover, today, and inactive-day states.
- Final clean build after DatePicker styling: 0 warnings and 0 errors.

- Moved the Capsules navigation button into the existing left footer navigation stack beside Room and Memories; it no longer overlays shelf paging controls.
- Final clean build after footer navigation correction: 0 warnings and 0 errors.

- Polished the Time Capsules screen header: Back to Memory Room is now compact and left-aligned instead of stretching across the header.
- Removed the visual footer collision by using a fixed-width Capsules navigation button and hiding Memory Room while Time Capsules is active.
- Added a centered, themed empty state with a direct Create your first capsule action.
- Clean build after the capsule UI polish: 0 warnings and 0 errors.

- Corrected Time Capsules layout visibility so Memory Room artwork and shelf controls are fully hidden while the capsule screen is active.
- Added chrome hit-test support to the programmatic Memory Room back button, New capsule button, and minimize/maximize/close controls.
- Final clean build after the UI correction: 0 warnings and 0 errors.

- Added a visible Time Capsules navigation button to the shared footer area; it opens the capsule list and New capsule editor.
- Follow-up build after navigation correction: passed with 0 warnings and 0 errors.

- Follow-up fix: manual Memory Rain now accepts any non-excluded memory that has not been resurfaced today; automatic Memory Rain still requires an earlier event date and remains limited to once per local day.
- Follow-up fix: when manual Memory Rain has no eligible memory, the themed panel now displays a readable explanation instead of appearing to do nothing.
- Capsule world positions are loaded into the active jar collection and persisted when legacy capsules have no normalized coordinates.
- Final build after the interaction fix: passed with 0 warnings and 0 errors.
- Final bounded launch: passed; the executable was observed for four seconds and terminated. No executable process remains.

- Integrated supplied time_capsule_sealed.png, time_capsule_open.png, and the 256x160 capsule sheet contract. Existing valid normalized positions are preserved; legacy missing positions receive one persisted ground placement during jar load.
- Integrated capsule world rendering with nearest-neighbor scaling, the documented (0.50, 0.92) ground anchor, hover glow/tooltips, and click routing to the existing open/convert flow.
- Integrated memory_rain_glow.png as cached, non-interactive decoration and the four 1600x900 period overlays selected from WorldTimeService at subtle opacity below glass/reflection layers.
- Asset verification: passed for all supplied Phase 5 files — capsule images 128x160, capsule sheet 256x160, Memory Rain glow 256x256, and period overlays 1600x900; all decoded as Bgra32 with alpha.
- Interactive verification of capsule hover/click, tooltip display, and period state transitions: NOT VERIFIED in this environment.

- `dotnet build`: passed with 0 warnings and 0 errors after Phase 5 implementation.
- Static scan: no `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()` calls in application source.
- Bounded launch smoke test: passed; the executable started, remained responsive for five seconds, and was then terminated cleanly. No test process was left running.
- Interactive verification of capsule dialogs, date boundaries, deletion confirmation, Memory Rain, settings persistence, and existing Spirit/memory interactions: NOT VERIFIED in this environment.
- Capsule artwork is not supplied yet; capsules remain accessible through the dedicated screen and do not use procedural replacement art.

## Phase 1 — Foundation

- [x] Clean WPF .NET 10 project structure.
- [x] Core models for jars, memories, world state, and settings.
- [x] System.Text.Json persistence with schema version fields.
- [x] Atomic writes using `.tmp`, replacement, and `.bak` recovery.
- [x] Basic model validation while loading.
- [x] Cozy fantasy application shell with Memory Room navigation.
- [x] Reusable theme resources, colors, typography, buttons, and layout.
- [x] Rendering and asset-loading contracts for future sprite worlds.
- [x] VS Code build/debug configuration.

## Phase 2 — Visual experience and Sakura Jar

- [x] Reworked shell toward a full-window cozy room composition with unobtrusive navigation.
- [x] Added dedicated Sakura Jar navigation and world surface.
- [x] Added centralized throttled animation clock with configurable 15/30/60 FPS.
- [x] Animation pauses while the window is minimized.
- [x] Added cached layered PNG loading and sprite-sheet frame selection.
- [x] Added per-monitor DPI manifest, layout rounding, and nearest-neighbor pixel-art scaling.
- [x] Added exact production asset contract in `ASSET_SPEC.md`.
- [x] Integrated all 13 supplied Sakura PNG assets as WPF resources.
- [x] Verified supplied dimensions, alpha-capable cutouts, frame bounds, and visual layer content.
- [x] Integrated the supplied room wall, shelves, lamp glow, jar thumbnail, world layers, glass overlay, and sprite sheets.
- [x] Matched sprite frame rates: rabbit 6 FPS, fireflies 8 FPS, petals 10 FPS.
- [x] Corrected world composition to preserve the 16:9 artwork aspect ratio and keep every full-canvas layer aligned.

## Pending

- Memory editing UI, attachments, capsules, import/export, and localization.

## Technical decisions

- No database or external runtime dependency; persistence is local JSON.
- Detailed jar files live in separate folders so they can be loaded independently.
- Plain JSON is intentionally not described as encrypted.

## Known limitations

- Supplied Sakura art is integrated. Other themes still have no artwork and will remain unimplemented until their assets are provided.
- Memory editing, attachments, capsules, import/export, and localization remain pending.
- The empty-room prompt remains intentionally functional; it is not demo data.

## Asset verification notes

- All 13 expected files are present under `Assets/` and are compiled into `MemoryJar.g.resources`.
- Full-canvas room/world assets are 1600×900. The thumbnail is 320×360. Rabbit, firefly, and petal sheets are 1536×192, 384×64, and 1024×128 respectively, matching the specification.
- The wall and world-back images are opaque RGB PNGs as intended. The remaining environment, glass, and sprite artwork uses alpha-capable PNGs with transparent cutouts.
- Frame-bound inspection found all rabbit, firefly, and petal frames contained within their declared cells; no clipping or cross-frame bleed was found.
- No artwork defects were observed during visual inspection. Pond ripples and lantern glow are now supplied and integrated as authored animation overlays.

## Phase 2.1 â€” Premium UI/UX polish

- [x] Added custom vector window controls for minimize, maximize/restore, and close.
- [x] Added dark-background contrast, hover/pressed states, and red-tinted close hover state.
- [x] Enabled custom chrome resizing through WPF `WindowChrome` while preserving caption dragging.
- [x] Expanded the cozy design system with primary, secondary, icon, back, navigation, tooltip, input, and dialog styles.
- [x] Replaced dashboard-style jar cards with transparent collectible jars positioned directly over the illustrated shelves.
- [x] Added responsive 1600×900 artwork-space composition using `Viewbox` scaling.
- [x] Added jar hover glow, shadow, subtle scale feedback, and truncated names.
- [x] Fixed empty-state visibility so it appears only when there are no jars.
- [x] Improved Sakura Garden header hierarchy and added a minimal themed HUD.
- [x] Preserved asynchronous startup and verified no blocking task calls remain.

## Phase 2.1 verification

## Phase 3 — Memory System & Living World

- [x] Extended the existing `Memory` model with updated timestamps, photo attachment path, normalized world position, schema version, and compatible emotion aliases.
- [x] Added asynchronous per-jar memory CRUD persistence in `memories.json` with atomic writes, backup recovery, validation, and separate `media/` attachments.
- [x] Added deterministic Sakura placement zones, collision spacing, emotion-to-object mapping, and world growth persistence.
- [x] Added themed memory editor with title, date, emotion, journal content, tags, photo selection, object preview, validation, and unsaved-change confirmation.
- [x] Added Sakura HUD Add Memory action.
- [x] Added interactive memory object hover titles/dates and click-to-detail behavior.
- [x] Added edit and delete flows with confirmation and immediate world/list updates.
- [x] Added searchable chronological Memories screen with emotion filtering and date sorting.
- [x] Added local photo copying with relative attachment paths and supported image validation.
- [x] Reused the centralized `AnimationClock`; memory objects do not create independent timers.

## Phase 3 verification

- `dotnet build`: passed with 0 warnings and 0 errors.
- Bounded application launch: process started successfully and was terminated after the smoke test.
- Static scan: no `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()` calls exist in application source.
- The supplied runtime host cannot load the .NET 10 WPF assembly through its PowerShell reflection environment, so direct CRUD probing from that host was not counted as a product test.

## Phase 3 limitations

## Phase 3.2 — Critical Interaction Fixes & World Polish

- [x] Fixed caption-area mouse interception by opting interactive chrome controls into `WindowChrome.IsHitTestVisibleInChrome`.
- [x] Restored minimize, maximize/restore, close, Sakura back, and Add Memory command paths.
- [x] Added persistent shelf page/slot migration for existing jars.
- [x] Added named Create Jar dialog and automatic first-available shelf slot assignment.
- [x] Added responsive shelf pages and drag/drop jar swapping with collision prevention.
- [x] Improved shelf labels and preserved normalized artwork-space positioning.
- [x] Enlarged the rabbit to approximately 2.5× and added shared-clock idle, walk, hop, blink, and sit states within a ground-safe zone.
- [x] Increased petal density and added shared-clock drift/fall phases plus independently phased firefly movement/glow.
- [x] Added cached memory-object hover emphasis without procedural replacement artwork.

## Phase 3.2 verification

- `dotnet build`: passed with 0 warnings and 0 errors.
- Bounded launch smoke test: process started successfully and was terminated after verification.
- Static blocking-call scan: no `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()` calls found.
- Desktop mouse verification: NOT VERIFIED in this environment. The root cause was identified and fixed structurally; manual testing is still required for window controls, drag/drop, and all end-to-end CRUD clicks.
- Root cause: the custom `WindowChrome` caption region was intercepting controls placed in the caption-height rows. Fix: interactive controls now set `WindowChrome.IsHitTestVisibleInChrome="True"`; content views are no longer allowed to sit over one another.
- Integrated supplied pond ripple and lantern glow sheets with cached frame crops, nearest-neighbor rendering, inactive-screen gating, and minimized-window pausing through the shared `AnimationClock`.

## Phase 3.3 — Sakura environmental animation assets

- [x] Pond ripple sheet integrated above the existing pond layer at 2 FPS without changing world coordinates.
- [x] Lantern glow sheet integrated at `(850,345)` in the 1600×900 room artwork coordinate space at 4 FPS.
- [x] Both overlays are mouse-transparent and do not intercept world, jar, or navigation input.
- [x] Frame crops are cached and reused by the shared animation clock.
- [x] Sakura animation is inactive outside Sakura Garden; lantern animation is inactive outside Memory Room.

## Phase 3.3 — Interaction and placement fixes

- [x] Replaced the shared memory candidate list with object-specific Sakura zones: ground, pond edge, and open air.
- [x] Added one-time migration and persistence for legacy positions that are outside the correct zone; valid saved coordinates are preserved.
- [x] Added collision-aware memory dragging within the world and asynchronous position persistence.
- [x] World memory collections now invalidate the renderer immediately when memories are added or deleted.
- [x] Reworked jar input routing to use a drag threshold, mouse capture, explicit drag state, routed drag-over handling, and click-on-release behavior so dragging does not open a jar accidentally.
- [x] Added visible async command error reporting instead of leaving failed deletion or persistence operations silent.
- [x] Confirmed rabbit sheet contract: 1536x192, eight 192x192 frames, transparent frame bounds, consistent feet row near 168, and no observed cross-frame bleed. Movement remains constrained to the lower ground path.

### Phase 3.3 verification

- `dotnet clean; dotnet build`: passed with 0 warnings and 0 errors. The clean was required because stale WPF BAML intermediates initially caused BG1002 missing-file errors.
- Static scan: no `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()` calls found in application source.
- Bounded launch and end-to-end desktop mouse verification: NOT VERIFIED in this environment. The source paths for placement migration, memory movement persistence, jar drag/drop, and deletion refresh are implemented, but actual mouse gestures and restart persistence require an interactive Windows desktop session.
- Rabbit artwork inspection: no source defects observed; no renderer workaround or replacement artwork was added.

## Phase 3.4 — Critical interaction fixes

- [x] Restored jar click behavior by separating click-on-release from drag state; a normal press/release opens the tracked jar, while a threshold-crossing gesture is marked as a drag and cannot open it.
- [x] Consolidated jar movement around one WPF `DragDrop` operation. Mouse capture is used only before the threshold, released before `DoDragDrop`, and released again in cleanup. Drag feedback dims the source jar; occupied slots continue to swap through the existing persisted shelf-slot operation, while invalid drops leave the model unchanged.
- [x] Made deletion refresh authoritative by reloading the active memory source from JSON after atomic deletion. This updates the Sakura renderer, Memories list, selected detail state, and growth indicator from persisted data instead of relying only on removing one in-memory reference.
- [x] Replaced the inherited ComboBox appearance with a reusable dark cozy template: explicit collapsed and popup backgrounds, cream text and arrow, readable selected/hover/disabled item states, and the specified plum/lavender border palette.

### Phase 3.4 root causes and verification

- Jar click regression root cause: the previous routed mouse-up workaround depended on `OriginalSource` after mouse capture and could leave the normal Button click path handled. The fix uses the tracked jar source and an independent dragged flag.
- Jar drag root cause: capture state and WPF drag state were being treated as the same state, and the drag state was cleared before the routed mouse-up arrived. The fix separates threshold, active drag, and completed-drag state and guarantees cleanup.
- Deletion reliability issue: the previous flow updated only the currently loaded collection after persistence. The fix reloads the active source from the JSON repository after deletion, so restart and view refresh use the same authoritative result. Exceptions remain visible through the async command error dialog.
- ComboBox readability root cause: `CozyComboBox` set only base colors and inherited the default item/popup template, which did not preserve the cozy dark palette or selected-item contrast.
- `dotnet clean; dotnet build`: passed with 0 warnings and 0 errors.
- Bounded launch smoke test: process started successfully and was terminated; no MemoryJar process remained.
- Static blocking-call scan: no `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()` calls found in application source.
- Actual mouse verification of click-vs-drag, shelf swapping, deletion clicks, restart persistence, and expanded ComboBox rendering: NOT VERIFIED in this environment and still requires an interactive Windows desktop session.

## Follow-up interaction corrections

- [x] Added a visible per-memory Delete action to generated Memories list rows, while preserving the existing detail-panel delete flow.
- [x] Added visible per-jar delete controls over the shelf artwork with confirmation and removal of the jar's persisted data directory.
- [x] Replaced the unreliable internal WPF `DoDragDrop` path with one manual capture/threshold/slot-hit-test flow. The artwork remains the 1600x900 coordinate authority; occupied slots swap and persist through `MoveJarAsync`, while drops outside a slot leave the original shelf position unchanged.
- [x] Added refresh hooks so generated delete controls are restored after navigation, collection refreshes, new jars, and shelf-page changes.
- Build verification after these corrections: `dotnet clean; dotnet build` passed with 0 warnings and 0 errors.
- Desktop mouse verification remains NOT VERIFIED here; manual confirmation is still required for the visible controls, click-vs-drag behavior, slot swapping, and destructive confirmations.

## Follow-up UI visibility and jar interaction correction

- [x] Added a shared `DeleteActionButton` style so memory and jar deletion actions use the same readable danger treatment as the rest of the design system.
- [x] Memory list rows receive an explicit visible Delete action after item generation; the detail-panel Delete action remains available.
- [x] Jar delete actions are now rendered as larger `Delete jar` controls aligned below each visible shelf jar, with confirmation before removing the jar data directory.
- [x] Jar buttons are wired directly after visual generation and again after shelf-page refreshes, so mouse-up handling no longer depends only on the parent routed event.
- [x] Jar drag hit-testing uses the resolved 1600x900 artwork grid after `Loaded`, with system drag thresholds and occupied-slot swapping.
- [x] The Sakura HUD continues to expose `GrowthText` (`N memory · world growth X%`) in the upper-left jar status panel; it is driven by the active jar's loaded memory collection.
- Build and bounded launch after correction: passed with 0 warnings/errors; test process terminated successfully.
- Interactive desktop verification remains NOT VERIFIED in this environment.

## Phase 4 — Memory Spirit & Companion System

- [x] Added backward-compatible per-jar `MemorySpirit` persistence with identity, parent jar, name, species, personality, bond level/experience, creation time, interaction count, and memories-celebrated statistics.
- [x] Existing jars receive the default Sakura Rabbit spirit named Mochi during asynchronous startup migration; new jars receive one immediately.
- [x] Added deterministic finite-state spirit behavior using the centralized `AnimationClock`: idle, walk, hop, blink, sit, sleep, explore, happy, and celebrate.
- [x] Restricted spirit movement to the existing Sakura lower-ground path and memory-accessible ground positions; airborne memories are not moved and may only influence exploration when a reachable ground target exists.
- [x] Reused the supplied rabbit sheet with state-specific frame mapping, nearest-neighbor rendering, feet anchoring, and horizontal direction flipping.
- [x] Added spirit click reactions with a five-second interaction cooldown and asynchronous bond persistence.
- [x] Creating a memory awards deterministic bond experience and triggers a short celebration reaction.
- [x] Added a themed Spirit Profile panel with cropped rabbit portrait, editable name/personality, species, current activity, bond progress, and interaction statistics.
- [x] Updated `ASSET_SPEC.md` with the exact optional dedicated spirit action-sheet contract; no missing artwork was fabricated.

### Phase 4 verification

- `dotnet clean; dotnet build`: passed with 0 warnings and 0 errors.
- Bounded launch verification: process startup verified and test process terminated.
- Existing persistence remains JSON/atomic and spirit fields are migrated through existing jar JSON files.
- Desktop verification of clicking the spirit, profile editing, state visuals, restart persistence, and independent multi-jar spirit behavior: NOT VERIFIED in this environment.
- Dedicated spirit action artwork is not supplied; existing rabbit frames are intentionally reused.
- Memory firefly presentation was refined with a larger scale and soft sprite-based glow to distinguish memory objects from ambient fireflies.
- Memory detail actions now use the shared danger style for Delete and expose a visible Close memory action without entering Edit mode.
- Build and bounded launch after this correction: passed with 0 warnings and 0 errors; no test process remained.
- Corrected memory detail layout: Close memory is now a fixed-size action instead of a stretched DockPanel bar, and tags display as readable comma-separated text instead of the .NET list type name.
- Enlarged Peace memory fireflies again and added a soft radial sprite glow to distinguish them from ambient fireflies.
- Build and bounded launch after the detail-layout correction: passed with 0 warnings and 0 errors; no test process remained.

## Phase 4.1 — Updated rabbit action artwork

- [x] Registered `rabbit_spirit_actions_sheet.png` in the centralized asset catalog.
- [x] Verified both rabbit sheets are 1536×192 with eight 192×192 horizontal frames and transparent alpha content.
- [x] Basic `rabbit_sheet.png` is used for idle, walk, hop, blink, and sit.
- [x] Dedicated action sheet is used for happy frames 0–1, celebrate frames 2–3, sleep frames 4–5, and explore frames 6–7.
- [x] Both sheets use cached frame crops, 6 FPS animator definitions, nearest-neighbor rendering, shared AnimationClock updates, and the existing feet-anchor/direction-flip path.
- Build and bounded launch verification completed after integration; interactive state-transition inspection remains NOT VERIFIED in this environment.
- Corrected Sakura HUD pluralization: `1 memory` and `N memories`.
- Jar input was tightened again: window-level preview handlers now own jar press/move/release routing, use the resolved 1600x900 artwork surface, and exclude the small corner delete button from drag initiation.
- Jar delete UI is now a compact `×` action in the upper-right corner of each visible jar instead of a large text button.
- Jar drag hit-testing now uses the actual rendered jar button bounds transformed back into `RoomView`, avoiding mismatches caused by the scaled `Viewbox`; the delete overlay is explicitly sized, transparent, topmost, and always visible.
- Build and bounded launch after this correction: passed with 0 warnings/errors; no test process remained.
- Corrected the jar-delete overlay input regression: its full-size Canvas no longer has a transparent background that intercepts all jar clicks; only the compact `×` child buttons receive input, while the jars underneath remain clickable and draggable. The `×` visual now has explicit always-visible colors and opacity.
- Adjusted jar deletion UX per feedback: the `×` is hidden by default, appears on jar hover, uses a transparent borderless icon style, and remains available while moving the pointer from the jar onto the icon.

- Dedicated crystal droplet, seedling, golden star, and small stone artwork is now integrated from `Assets/Memories/Sakura/`.
- Photo thumbnails are not yet downsampled; detail views load the original local photo only when opened.
- Interactive manual testing of every requested resolution/DPI combination requires a desktop session.
- Memory Spirit, Time Capsule, Memory Rain, and other later mechanics were intentionally not implemented.

## Phase 3.1 — Sakura memory object assets

- [x] Integrated `crystal_droplet.png`, `seedling.png`, `golden_star.png`, and `small_stone.png` through the existing asset loader.
- [x] Verified all four files are 32-bit RGBA PNGs with partial alpha transparency.
- [x] Applied the documented authored anchors and native pixel dimensions scaled by the preserved 16:9 world scale.
- [x] Kept persisted normalized memory coordinates unchanged.
- [x] Reused the same rendered bounds for hover glow, tooltip state, and click hit testing.
- [x] Added nearest-neighbor visual previews for all memory emotion mappings in the editor.

## Phase 3.1 verification

- Asset dimension verification: passed — 96×96 droplet, 128×128 seedling, 96×96 star, 96×96 stone.
- Alpha verification: passed — all files contain transparent and partially transparent pixels.
- Anchor verification: passed — seedling and stone ground anchors align at the lower opaque silhouette edge; droplet and star use their specified center anchors.
- `dotnet build`: passed with 0 warnings and 0 errors.
- Bounded launch smoke test: process started successfully and was terminated after verification.

- `dotnet build`: passed with 0 warnings and 0 errors.
- Bounded launch smoke test: process started successfully and was terminated after verification to avoid executable locks.
- Repository scan: no `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()` calls remain.
- Layout is structurally prepared for 1024×768, 1280×720, 1366×768, 1920×1080, and per-monitor DPI scaling through the fixed artwork coordinate space and `PerMonitorV2` manifest. Interactive manual inspection at every requested DPI/resolution still requires a desktop session.
- Bounded desktop launch and termination: pending final run after documentation.
- Bounded desktop launch and termination: passed; executable started for four seconds and was terminated cleanly with no process remaining.
- Documentation correction: the 19 Galaxy PNGs are now supplied in Assets and integrated; the earlier missing-art note applies only to the pre-integration state.

### Phase 8 backlog — Galaxy visual polish

- Galaxy jar thumbnail now crops transparent source margins at load time so its visible artwork fills the same 150x168 shelf display area as Sakura without stretching the authored pixels.

- Review the one-pixel authored cat foot-silhouette variation between frames ending at source rows 167 and 168 if visual continuity requires an artwork revision.
- Perform interactive desktop review of Galaxy island surface alignment at all supported window sizes/DPI settings; static normalized placement points are implemented but visual inspection is not available here.
## Phase 8.3.6 — Stress Test & Final Benchmark
- [x] Reconciled existing raw Release benchmark files in `PERFORMANCE_FINAL_BENCHMARK.json`.
- [x] Added final performance, stress-test, data-integrity and release-readiness reports.
- [x] Removed the rejected retained-rendering prototype from runtime and profiling entry points; historical measurements remain preserved.
- [x] Added bounded profiling measurement-window arguments and build-verified the changes.
- [ ] Long stability, navigation automation, audio-enabled profiling and dedicated service-level data-integrity harness remain NOT VERIFIED.

### Phase 8.3.6 verification
- Release build: passed with 0 warnings/errors.
- Isolated bounded profiler smoke: process launched and was terminated; probe handoff was unavailable, so no smoke metrics were claimed.
- Desktop interaction, long-run stability, GPU/managed heap, audio-enabled and photo stress: NOT VERIFIED.

## Automatic Memory Rain follow-up
- [x] Automatic Memory Rain now checks after application startup when enabled.
- [x] Automatic suggestions are limited to one displayed suggestion per local calendar day and do not appear while editor/settings/delete dialogs are open.
- [x] Manual `Visit random memory` remains independent and available on demand.
## Phase 9 — Simple Windows Packaging
- [x] Added application version `1.0.0` / file version `1.0.0.0`.
- [x] Published Release `win-x64` self-contained without trimming or single-file publishing.
- [x] Verified 399 published files, embedded resource inventory (166 PNG and 18 audio resources), runtime config and native runtime files.
- [x] Created `dist/MemoryJar-v1.0.0-win-x64.zip` without user data, backups, profiling reports or test fixtures.
- [x] Published executable started successfully with an isolated temporary data root.
- [ ] Normal GUI close was not confirmed by the bounded automation and required forced process termination; manual close verification remains pending.
- Packaging publish emitted `NU1900` because this environment could not reach NuGet vulnerability metadata; publish itself succeeded.
## Phase 9 packaging correction
- [x] Confirmed `Version`, `AssemblyVersion` and `FileVersion` are `1.0.0` / `1.0.0.0`.
- [x] Added `MemoryJar.ico`, derived from the supplied Sakura jar artwork with transparent background and nearest-neighbor scaling, and configured it through `ApplicationIcon`.
- [x] Rebuilt and republished the self-contained package; the embedded executable icon was extracted successfully at runtime inspection.
- [x] Recreated `dist/MemoryJar-v1.0.0-win-x64.zip` after icon integration.
