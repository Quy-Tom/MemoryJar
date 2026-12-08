# Phase 8 Verification Backlog
## Phase 8.3.5 — Data and storage follow-up

- [ ] Add a dedicated bounded service benchmark harness for CRUD, search/filter, backup restore and Connected Jar import/export latency/allocation measurements.
- [ ] Verify concurrent repository operations and cache invalidation after restore/import with isolated automated tests.
- [ ] Test corrupted JSON/attachments and missing media recovery end-to-end without production data.
- [ ] Measure orphaned attachment reporting; do not automatically delete user media.
- [ ] Evaluate Memories-screen virtualization only after measured large-collection UI evidence.

## Phase 8.3.4a — Deep rendering follow-up

- [ ] Capture managed heap, WPF rendering tier, compositor/native bitmap and GPU attribution with ETW/.NET diagnostic tools.
- [ ] Add bounded UI navigation automation for Memory Room, active world, return-to-room, minimize/restore and repeated theme/period switching.
- [ ] Keep the Sakura DrawingGroup prototype rejected unless a future implementation avoids the measured 320–436 MiB residency increase.
- [ ] Investigate a spatial hit-test/render strategy for 1,000 memories without capping, hiding or repositioning objects.

## Phase 8.3.4 — Rendering follow-up

- [ ] Perform manual visual comparison across all four themes and four periods, including crossfade, glass, foreground occlusion and nearest-neighbor alignment.
- [ ] Investigate the observed Galaxy 60 FPS after-sample regression before considering more aggressive retained rendering.
- [ ] Measure WPF rendering tier, GPU usage, managed allocations and compositor memory with ETW/.NET tools.
- [ ] Evaluate a spatial index/virtualized hit-test strategy for 1,000-memory worlds without imposing a visible-memory cap.
- [ ] Automate bounded theme/period switching and verify AssetLoader eviction/residency under transitions.

## Phase 8.3.2 — Profiling follow-up

- [ ] Capture per-process GPU usage, WPF rendering tier, managed allocations and GC pauses on a machine with ETW/.NET diagnostic tools available.
- [ ] Add a bounded minimize/restore driver and measure inactive CPU/render behavior with the same isolated fixtures.
- [ ] Repeat the baseline with 3- and 30-jar fixtures and large memory/photo collections.
- [ ] Perform manual desktop verification of window resizing, DPI scaling, theme switching and visual quality after runtime changes.
- [ ] Reconsider static world-layer composition only after profiling evidence and hit-testing regression coverage justify it.

## Phase 8.1.4 — Forest atmosphere follow-up

- [ ] Manual desktop verification remains for Forest Morning/Afternoon/Evening/Night brightness, water alignment, foreground occlusion, Maple visibility and glass composition.
- [x] Corrected the supplied Forest asset placement from nested `Assets/Assets/Worlds/Forest` to the runtime contract paths without replacing existing base artwork.


## Phase 8.1.8 — Atmosphere and glass follow-up

- [ ] Manual desktop verification remains for Galaxy/Ocean four-period readability, shared-glass subtlety and Sakura/Forest reflection regressions at target DPI/window sizes.
- [x] Replaced the stale missing shared-glass path after verifying the supplied asset is a sparse generic front layer; no opaque duplicate rim was introduced by source inspection.

## Phase 8.1.7 — World rendering follow-up

- [ ] Desktop visual verification remains for all four themes × four periods, including Morning brightness, period crossfade, foreground occlusion and reflection subtlety.
- [ ] Ocean source artwork contains visibly enlarged pixel clusters despite 1600×900 canvas dimensions; replace only with authored remaster artwork.
- [ ] Supply a generic shared jar-glass front asset before correcting the stale `AssetCatalog.JarGlass` path; the current file is Sakura-specific and the referenced path is missing.

## Phase 8.1.5 — Memory Room remaster follow-up

- [x] Added responsive room title-bar Grid and separated room-header copy from busy artwork with a restrained backing surface.
- [x] Added explicit shelf visible-bottom baseline documentation and deterministic runtime slot definitions without changing persisted page/slot values.
- [x] Hidden the duplicate theme subtitle under interactive jars; future artwork must reserve clean shelf surfaces and avoid baked-in decorative interactive-looking jars.
- [x] Created `MEMORY_ROOM_REMASTER_SPEC.md` for the next authored artwork pass.
- [ ] Manual QA remains for shelf contact at all target resolutions/DPI, thumbnail transparent-padding alignment, background sharpness, aspect-ratio side fill, title-bar controls, and complete Room/Memories/Capsules/Settings navigation.
- [ ] Existing supplied room artwork remains an alignment-preserving intermediate asset, not a final high-resolution remaster.
- [ ] Manual visual verification remains for exact jar-to-shelf contact, visible bounds against baked props, lantern glow registration and the four target resolutions/DPI; the supplied notes explicitly mark WPF runtime verification as pending.

## Phase 8.1.2 — Galaxy atmosphere integration

- [x] Integrated and statically verified the supplied 16 Galaxy period files with independent base fallback.
- [ ] Manual review remains for Galaxy period crossfade appearance, island/nebula/crystal pixel registration, visual cache pressure, DPI scaling and desktop interactions.
- [ ] Existing UI polish and Spirit movement visual issues remain deferred to Phase 8.2; this integration did not modify them.

## Phase 8.1.2b — Theme-aware Memory Editor

- [x] Confirmed the original defect: `MemoryDraftViewModel.ObjectPreviewLabel` used a Sakura-only switch, while the preview image control already resolved its asset from the current theme; Galaxy Love therefore showed mismatched label/image behavior.
- [x] Confirmed the custom ComboBox template displayed `SelectionBoxItem` without a reliable label template, allowing raw `EmotionOption` text to appear.
- [x] Registry is now the single object contract for names, paths, dimensions, anchors, airborne/edge zones and persisted object enum values.
- [x] Existing persisted `VisualObject` mismatches are left untouched; theme/emotion rendering and new saves use registry resolution. No silent data migration was performed.
- [ ] Manual desktop QA remains for Galaxy Love preview, all theme/emotion popup states, existing-memory edit ownership, dialog scrolling/clipping and visual placement against authored artwork.

## Phase 8.1.2a — Multi-world rendering and movement fixes

- [x] Replaced Sakura-only world identity strings in the active jar title, description, growth/empty-state message and Memory Room jar subtitle with theme-registry bindings.
- [x] Galaxy Luna now uses four waypoints on the connected lower-middle island; movement is sampled along each segment and rejects invalid terrain/exclusion crossings.
- [x] Forest movement is split into two connected waypoint groups so Maple cannot cross the stream/tree exclusion area; Sakura and Ocean retain their single valid path groups.
- [x] Removed the duplicate lower-left world-time HUD; the title bar remains the sole `World: ...` indicator.
- [x] Replaced the Sakura title-bar DockPanel composition with a responsive Grid containing left navigation, star-sized world identity content and an auto-sized right action/control column.
- [x] Confirmed Galaxy artwork dimensions and renderer scale in `RENDERING_CONTEXT.md`; no artwork or persisted positions were changed.
- [ ] Manual desktop validation of title-bar resizing, all theme switching visuals, continuous terrain contact, DPI behavior and window hit testing remains pending.

This backlog records verification work only. Phase 8.1.0 does not add features or modify user data. “Unverified” means no manual desktop session was available; it is not a claim that the behavior is broken.

## Confirmed audit findings

- `Assets/Worlds/Sakura/Objects/time_capsule_sheet.png` is unused because the runtime uses separate sealed/open capsule images. Keep it as an optional source asset; do not delete it.
- Shared `WorldLayerDefinition` uses one `Foreground` field for Sakura pond water, while Ocean/Forest use it for true foreground occlusion. This currently renders correctly for the supplied compositions but is a semantic replacement-artwork risk.
- Placement is represented by predefined points plus rectangular Forest exclusions, not authored polygons. A remaster must keep the current normalized coordinates compatible and may require a visual-zone audit.
- No whole-file PNG/audio duplicates were found. Sakura petal/firefly sheets are intentionally reused for ambient effects and memory objects.

## Manual desktop verification — all themes

- [ ] Jar click opens the intended world; decorative layers do not intercept input.
- [ ] Minimize, maximize/restore, close and custom window chrome work at all target window sizes and DPI scales.
- [ ] Automatic shelf placement remains collision-free and readable. Free-position jar dragging remains deferred and must not be implemented in this phase.
- [ ] Sakura, Galaxy, Ocean and Forest theme selection, switching, reopening and persistence.
- [ ] Memory create, edit, delete, detail close, object click, hover, drag placement and restart persistence.
- [ ] Ground, edge and airborne objects remain visually suitable after remastered layers are installed.
- [ ] Spirit movement, frame transitions, anchors, direction flips, click reaction, profile editing, bond persistence and inactive-screen pause.
- [ ] Time Capsule creation, sealed/unlocked boundary, object alignment, open-to-memory conversion, delete and restart persistence.
- [ ] Memory Rain eligibility, daily limit, exclusion, manual revisit, dialog suppression and settings persistence.
- [ ] World time period transitions, overlay opacity, fixed/disabled modes and minimized behavior.
- [ ] Settings persistence for FPS, reduced motion, audio channels, mute and minimized audio pause.
- [ ] Audio playback, fade transitions, MediaEnded looping, volume/mute behavior and no duplicate tracks.
- [ ] Backup create/preview/restore, corrupted backup recovery, retention and safety archive behavior.
- [ ] Connected Jar export/import: full/selected/gift modes, photos, Spirit inclusion, opened capsule inclusion, duplicate names, cancellation, malicious/corrupt package errors and rollback.

## Rendering and performance review

### Phase 8.3.6 final verification backlog

- [ ] Run the requested 5/10/5 minute stability sessions with reliable probe handoff.
- [ ] Automate or manually verify 50 jar opens, 40 theme switches, 40 period switches, minimize/restore, editor and photo cycles.
- [ ] Add a dedicated service-level integrity harness for CRUD, concurrency, corruption recovery, attachments, capsules, backup and Connected Jars.
- [ ] Measure audio-enabled performance, GPU usage, managed heap and real-photo cache behavior.
- [ ] Keep 1,000-memory rendering under review; no memory limit or data change is approved.

- [ ] Pixel-accurate layer alignment and foreground occlusion at 100/125/150% DPI and 1024×768, 1280×720, 1366×768 and 1920×1080.
- [ ] Compare actual authored anchors with visible feet/ground contact for rabbit, cat, turtle, fox, capsules and every memory object.
- [ ] Check frame-by-frame alpha bleed and pose continuity for all character/effect sheets.
- [ ] Confirm cached `BitmapSource` lifetime, crop-cache growth, theme switching cleanup and no per-frame disk access.
- [ ] Measure render load with large memory collections and verify centralized AnimationClock FPS behavior at 15/30/60.
- [ ] Verify photo thumbnails do not load full-size photos unnecessarily; add downsampling only if profiling/manual review demonstrates a problem.

## Remaster-specific follow-up

- [ ] Author Sakura replacement layers first using `REMASTERED_ASSET_SPEC.md`.
- [ ] Review Sakura Peace firefly memory scale against ambient fireflies.
- [ ] Confirm pond ripple registration and lantern center `(850,345)` after replacement artwork.
- [ ] Only after Sakura review, apply equivalent composition checks to Galaxy, Ocean and Forest.

## Phase 8.1.0b atmosphere review

- [x] Added data-driven period-layer paths with independent base fallback, explicit Sakura pond water, pre/post-object foreground timing, reduced-motion/minimized transition rules and active-period cache trimming.
- [x] Corrected the Galaxy shooting-star contract to use all 12 actual 128×128 frames at 8 FPS; this was a source/asset contract mismatch, not an artwork replacement.
- [ ] Manual visual review of four period backgrounds/layers at all target resolutions and DPI remains unverified because no desktop QA session is available.
- [ ] Review Sakura spirit path segments against authored ground/pond geometry. Current linear waypoints do not encode continuous terrain polygons; the Forest path’s long cross-scene segment and Galaxy island-to-island segments require artwork review before tighter path constraints are authored.
- [ ] Review period-specific firefly/environment visibility and transition quality with authored variants; no period variants currently exist, so automated fallback behavior is the only verified path.

## Phase 8.1.1a Sakura atmosphere follow-up

- [x] Integrated 16 alignment-preserving Sakura files: four period backgrounds and twelve ground/tree/pond-water variants.
- [ ] Manually inspect Morning, Afternoon, Evening and Night registration against the pond, tree canopy, shoreline, ground objects and ripple animation at target DPI/resolutions.
- [ ] Review the supplied artwork as an alignment-preserving intermediate revision; it is not the final high-resolution Sakura remaster.
- [ ] Period `water`, `foreground`, `atmosphere` and `reflections` variants were not supplied and correctly fall back to base assets; author and review them only in a later remaster step.
- [ ] Verify crossfade appearance, cache memory pressure and desktop hit testing. Automated source/fallback checks pass, but manual visual behavior remains unverified.
