# Rendering Context Export

This document is a read-only source-context summary for the Phase 8.1 remaster. It describes the current implementation, not proposed code changes. All normalized coordinates are in the preserved 1600×900 artwork space.

## Source of truth files

- `Controls/SakuraJarWorldControl.cs` — shared world renderer, composition order, hit regions, object/capsule rendering, spirit drawing, clipping and frame caches.
- `Worlds/WorldThemeRegistry.cs` — `WorldThemeDefinition`, `WorldLayerDefinition`, `WorldPlacementDefinition`, memory mappings, assets, anchors and theme settings.
- `Services/WorldTimeService.cs` — local-time period selection.
- `Services/MemoryRepository.cs` — emotion mappings, placement validity, collision radius, deterministic placement and migration.
- `Animation/SpiritBehaviorController.cs` — deterministic Spirit FSM and movement target selection.
- `Animation/AnimationClock.cs` — centralized WPF composition clock.
- `Rendering/RenderingContracts.cs` — `AssetLoader`, `SpriteSheetAnimator` and frozen image cache behavior.
- `Rendering/AssetCatalog.cs` — Sakura/common asset paths.
- `Services/ShelfLayout.cs` — shelf slot coordinates and page capacity.
- `MainWindow.xaml` — Memory Room artwork composition, jar thumbnail container, `Viewbox`, headers and controls.
- `MainWindow.xaml.cs` — dynamic overlays, lantern, runtime jar controls and theme-thumbnail loading.
- `Themes/Theme.xaml` — shared styles and resource dictionary.
- `MemoryJar.csproj`, `app.manifest` — WPF resources and PerMonitorV2 DPI declaration.

## Coordinate and clipping model

`SakuraJarWorldControl.WorldRect()` fits a 1600:900 rectangle uniformly inside the available control. It computes `width = RenderSize.Width`, `height = width / (1600/900)`, then if height exceeds the control it uses `height = RenderSize.Height` and `width = height * (1600/900)`. The rectangle is centered in the control. `OnRender` clips to `new Rect(RenderSize)` before drawing and pops the clip at the end.

The Memory Room uses a WPF `Viewbox Stretch="Uniform"` around a `Grid Width="1600" Height="900"`. The room images and the jar `ItemsControl` therefore share one fixed artwork coordinate space. The application manifest requests `PerMonitorV2`; layout rounding and device-pixel snapping are enabled. Actual multi-monitor DPI inspection remains unverified.

The current jar silhouette is the full shared `Assets/Jar/jar_glass_front.png` canvas `(0,0)-(1600,900)`, drawn above the world period overlay and below the world reflection layer. The world renderer does not define a separate geometric jar boundary; the authored transparent glass image is the silhouette/mask.

## Actual world rendering order

The code path is shared for all registered themes:

1. Fallback background rectangle if the back asset is missing.
2. `Layers.Back`.
3. `Layers.Atmosphere` when present.
4. `Layers.Ground`.
5. `Layers.Water` when present.
6. `Layers.Midground` when present.
7. `Layers.Foreground` before objects only for Sakura/Galaxy.
8. Sakura pond ripple frame, directly over the pond-water slot.
9. Spirit sprite.
10. Theme environmental sprite tracks.
11. Memory objects.
12. Time Capsules.
13. `Layers.Foreground` after objects for Ocean/Forest, providing authored foreground occlusion.
14. Sakura time-period overlay.
15. Shared `JarGlass` front layer.
16. Theme `Layers.Reflections`.
17. Memory Rain glow when its panel is open.

Theme-specific result:

- **Sakura:** `world_back → world_ground → sakura_tree → pond_water (stored in Foreground) → pond_ripples → Mochi → petals/fireflies → memories → capsules → period overlay → jar glass → glass_reflections → Memory Rain glow`.
- **Galaxy:** `world_back → world_islands (Ground) → nebula (Midground) → crystals (Foreground) → Luna → stars/shooting stars → memories → capsules → jar glass → glass_reflections`.
- **Ocean:** `world_back → underwater_light_rays at 0.22 → seabed → coral_reef → Bubbles → bubbles/fish/jellyfish → memories → capsules → foreground_decorations → jar glass → glass_reflections`.
- **Forest:** `world_back → sunlight_overlay at 0.18 → ground → waterfall_stream → ancient_trees → Maple → leaves/butterflies/fireflies → memories → capsules → foreground_vegetation → jar glass → glass_reflections`.

The shared `Foreground` field is semantically overloaded: Sakura’s pond water is drawn before objects, while Ocean/Forest foreground assets are drawn after objects. This is an identified replacement-artwork risk, not changed in this export.

## Normalized placement coordinates

Collision radius is `0.095`. `MemoryRepository.IsValidPosition` first requires `x` in `[0.06,0.94]` and `y` in `[0.14,0.93]`, then applies airborne/ground logic, Forest exclusions and collision checks. Existing valid coordinates are preserved; invalid legacy positions are assigned a deterministic candidate and saved.

### Sakura

- Ground: `(0.15,0.72)`, `(0.25,0.80)`, `(0.36,0.70)`, `(0.46,0.82)`, `(0.57,0.72)`, `(0.68,0.84)`, `(0.79,0.70)`, `(0.88,0.82)`.
- Airborne: `(0.18,0.34)`, `(0.31,0.46)`, `(0.45,0.29)`, `(0.58,0.43)`, `(0.72,0.32)`, `(0.84,0.48)`, `(0.91,0.27)`.
- Pond/edge: `(0.55,0.68)`, `(0.64,0.67)`, `(0.74,0.69)`, `(0.84,0.72)`, `(0.61,0.78)`, `(0.78,0.80)`.
- Ground validation is approximately `y >= 0.64`; airborne validation is `y <= 0.56`; crystal droplets accept pond-edge band or dry ground.
- Spirit walk path: `(0.30,0.735)`, `(0.38,0.735)`, `(0.46,0.735)`, `(0.54,0.735)`.
- Sakura tree contract anchor from the asset specification: `(0.33,0.30)`.
- Pond contract anchor from the asset specification: `(0.68,0.70)`; actual water shape is authored in `pond_water.png`, not represented as a polygon in code.
- Sakura shoreline placement is represented by the six edge points above; no separate code polygon exists.

### Galaxy

- Ground/islands: `(0.20,0.74)`, `(0.34,0.79)`, `(0.49,0.72)`, `(0.64,0.81)`, `(0.79,0.73)`, `(0.88,0.82)`.
- Airborne: `(0.16,0.25)`, `(0.30,0.39)`, `(0.45,0.22)`, `(0.59,0.34)`, `(0.74,0.24)`, `(0.88,0.42)`.
- Edges: `(0.27,0.68)`, `(0.43,0.67)`, `(0.61,0.70)`, `(0.78,0.68)`.
- Luna walk path: `(0.46,0.82)`, `(0.55,0.82)`, `(0.64,0.82)`, `(0.73,0.82)` on one connected lower-middle island. The controller validates each movement segment and never selects a waypoint from another walk group.

### Ocean

- Seabed: `(0.16,0.76)`, `(0.29,0.82)`, `(0.43,0.75)`, `(0.57,0.84)`, `(0.70,0.77)`, `(0.84,0.83)`.
- Swimming/air: `(0.16,0.28)`, `(0.30,0.46)`, `(0.45,0.34)`, `(0.59,0.55)`, `(0.74,0.39)`, `(0.88,0.27)`.
- Reef edges: `(0.22,0.68)`, `(0.38,0.70)`, `(0.56,0.67)`, `(0.74,0.71)`, `(0.86,0.69)`.
- Bubbles/Turtle walk path: `(0.24,0.76)`, `(0.38,0.78)`, `(0.54,0.76)`, `(0.70,0.80)`, `(0.84,0.77)`.

### Forest

- Ground: `(0.14,0.80)`, `(0.27,0.84)`, `(0.36,0.76)`, `(0.84,0.78)`, `(0.92,0.84)`, `(0.96,0.88)`.
- Airborne: `(0.17,0.30)`, `(0.31,0.48)`, `(0.45,0.25)`, `(0.59,0.42)`, `(0.74,0.34)`, `(0.87,0.52)`.
- Edges: `(0.14,0.70)`, `(0.30,0.70)`, `(0.84,0.69)`, `(0.94,0.72)`.
- Exclusion rectangles: `(0.43,0.34,0.30,0.38)` tree trunk/houses; `(0.58,0.68,0.25,0.25)` waterfall/central stream; `(0.34,0.78,0.43,0.15)` lower stream channel. The collision radius expands each exclusion during validation.
- Maple walk path: `(0.17,0.79)`, `(0.27,0.82)`, `(0.84,0.78)`, `(0.92,0.83)`.

## Spirit movement and frame mapping

`SpiritBehaviorController` seeds `Random` from the Spirit ID, starts at the first theme walk point, and moves only toward registry walk points. It clamps update delta to 0.25 seconds. Walk speed is `0.025` normalized units/sec, aquatic speed `0.030`, and Explore speed `0.035`. It flips horizontally when the target is left. Personality changes state probabilities; it does not change placement boundaries.

States: Idle, Walk/Swim, Hop, Blink, Sit/Rest, Sleep, Explore, Happy and Celebrate. Base sheets are used for idle, walk, hop, blink and sit/rest; action sheets are used for Happy, Celebrate, Sleep and Explore.

Frame mappings for all four themes: Blink `4–5`; Sit/Rest `6–7`; Sleep `4–5`; Happy `0–1`; Celebrate `2–3`; Explore `6–7`; Hop `2–3`; Walk/Swim base `0–3`; idle base `0–1`. Every theme sheet is 1536×192, 8×192×192, 6 FPS, anchor `(0.50,0.88)`. Current display size is source frame × `1.05 × pixelScale`.

Environmental sprite display scales and FPS:

- Sakura petals: 128×128, 8 frames, 10 FPS, scale `.27`; ambient fireflies 64×64, 6 frames, 8 FPS, scale `.18`; Peace memory firefly scale `.46`.
- Galaxy stars: 128×128, 8 frames, 6 FPS, scale `.30`; shooting stars use the registry’s shared primary/secondary contract and current configured frame dimensions.
- Ocean bubbles: 96×96, 8 frames, 8 FPS, scale `.30`; fish 192×128, 8 frames, 6 FPS, scale `.34`; jellyfish 128×128, 6 frames, 5 FPS, scale `.40`.
- Forest leaves: 128×128, 8 frames, 10 FPS, scale `.30`; butterflies 128×96, 6 frames, 6 FPS, scale `.34`; fireflies 64×64, 6 frames, 8 FPS, scale `.40`.

The registry’s exact frame dimensions and FPS are in `Worlds/WorldThemeRegistry.cs`; the renderer’s active scales are in `DrawAmbientSprites` and `DrawConfiguredEnvironment`.

Galaxy source audit: `world_back.png` and `world_islands.png` are 1600×900; `cat_sheet.png` is 1536×192 RGBA with eight 192×192 frames. The renderer uses nearest-neighbor scaling and draws the spirit at `192 × 1.05 × pixelScale` (about 201.6 world pixels before the uniform control scale); transparent margins in the authored frame can make the visible cat appear smaller. No source upscaling or filtering is performed.

## Memory Room and jar rendering

`MainWindow.xaml` composes `room_back_wall.png`, `room_lamp_glow.png`, and `room_shelves.png` in a 1600×900 `Viewbox`, then renders `VisibleJars` in a Canvas. `ShelfLayout.SlotsPerPage` is 4. Slot origins are:

- Slot 0 `(0.31,0.55)` → `(496,495)` artwork pixels.
- Slot 1 `(0.43,0.55)` → `(688,495)` artwork pixels.
- Slot 2 `(0.73,0.57)` → `(1168,513)` artwork pixels.
- Slot 3 `(0.82,0.57)` → `(1312,513)` artwork pixels.

Each jar container is 170×215. The thumbnail is 150×168 with `Stretch="Uniform"`; the label is inside a 160 px maximum-width dark border and is ellipsized. Automatic creation/import chooses the first available page/slot. Free-position dragging is deferred. `jar_glass_front.png` is the 1600×900 shared front glass layer in worlds; the Room jar thumbnail is a separate 320×360 asset.

## Time-period selection and overlays

`WorldTimeService.GetPeriod(AppSettings)` returns Night when mode is Disabled, the selected fixed period when mode is Fixed, and local time otherwise. Local boundaries are Morning `05:00–10:59`, Afternoon `11:00–16:59`, Evening `17:00–19:59`, Night `20:00–04:59`.

Only Sakura currently draws period overlays. `DrawPeriodOverlay` selects the four 1600×900 overlay PNGs and pushes opacity `.24`; tint/color is authored in each PNG and not generated by code. Ocean atmosphere is drawn at opacity `.22`; Forest sunlight is drawn at `.18`. Sakura lantern glow is an independent room overlay at opacity `.72`. No code recolors the existing world background.

## Cache lifetime and theme switching

`AssetLoader` uses a per-instance dictionary keyed by relative path. It loads pack URIs with `OnLoad`, preserves pixel format, freezes `BitmapImage`, and caches both successful and failed loads. `SakuraJarWorldControl` owns one loader, one frame crop dictionary keyed by `(path, frame)`, and a theme animator dictionary keyed by sheet path. These caches live as long as the control; `Unloaded` unsubscribes from `AnimationClock` but does not explicitly clear caches. Theme changes recreate the Spirit controller but do not clear image/frame caches. `AnimatedSpriteOverlay` owns an independent loader and frame cache for the room lantern.

The centralized `AnimationClock` subscribes to `CompositionTarget.Rendering` once when started, throttles to settings 15/30/60 FPS, and raises one shared frame event. It is paused when the main window is minimized. World controls and sprite overlays unsubscribe on unload; all animation layers are intended to be mouse-transparent.

## Feasibility: four time-of-day backgrounds per theme

Adding `world_back_morning.png`, `world_back_afternoon.png`, `world_back_evening.png`, and `world_back_night.png` for each theme is feasible without changing persisted normalized positions. The files would keep the same 1600×900 canvas, horizon, silhouette and coordinate registration. `WorldThemeDefinition` could expose an optional four-value background set with `world_back.png` as fallback. `WorldTimeService` already produces the period; the renderer would choose one path at draw time.

Foreground, water, vegetation, lighting and reflection layers can remain period-neutral when no authored variant exists. When variants are supplied, use optional period layer paths with the same canvas and composition alignment: period back first, then ground/water/vegetation, subtle period lighting, objects, foreground occlusion and glass/reflections. Never alter `WorldX/WorldY`, placement points, anchors or collision zones. A missing variant must fall back independently to the base layer rather than hiding the whole world.

Recommended memory strategy:

1. Keep only the selected theme and selected period’s background/optional overlays resident.
2. Resolve paths through the existing `AssetLoader` and cache by `(theme, period, path)`.
3. On period/theme change, load the new background asynchronously or on the UI-safe resource path, then release the previous period variant after the frame transition; retain the base fallback only while required.
4. Do not preload all 16 variants or duplicate full 1600×900 pixel buffers for every theme.
5. Keep sprite-sheet crops shared and unchanged; period changes must not recreate persisted entities or animation state.

No time-of-day background variants were implemented in this export.

## Phase 8.1.0b implementation update

The renderer now has an explicit `PondWater` layer separate from `Foreground`. Sakura renders tree, pond water, pond ripples, objects and final glass/reflections without using the generic foreground slot. `ForegroundAfterObjects` identifies Ocean and Forest post-object occlusion; Galaxy remains pre-object depth.

`WorldLayerDefinition.Periods` contains optional paths for each `WorldTimePeriod`: `world_back_{period}.png` plus `World/Periods/{Period}/{ground,water,pond_water,midground,foreground,atmosphere,reflections}.png`. `ResolveLayer` verifies each candidate through the cached `AssetLoader` and independently falls back to its base path. Disabled mode binds `UsePeriodLayers=false`, so it displays stable base artwork.

Period transitions use the existing `AnimationClock` for a short `.35` second crossfade and are skipped for reduced motion, inactive worlds or minimized windows. The Spirit controller, memory entities, capsule entities and normalized positions are not recreated. `AssetLoader.TrimExcept` evicts successful inactive-theme/period images while retaining failed-path sentinels; theme switching clears the world sprite crop/animator caches. Galaxy shooting stars are configured as 12 frames at 8 FPS to match the actual 1536×128 sheet.
