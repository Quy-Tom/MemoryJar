# Dynamic World Atmosphere 2.0 Asset Contract

Phase 8.1.0b contract for optional authored time-of-day artwork. This document does not require any of the files to exist for startup. Existing `World/world_back.png` and base layers remain the fallback. No placeholder artwork is allowed.

## Global registration rules

- Every full-world asset is exactly 1600×900 and is registered to the same origin, crop, jar silhouette, horizon and normalized coordinate system as the base theme.
- `world_back.png` remains the required opaque fallback. Period backgrounds are optional and named exactly `world_back_morning.png`, `world_back_afternoon.png`, `world_back_evening.png`, and `world_back_night.png`.
- Period-specific optional layers live below `World/Periods/{Period}/`, where `{Period}` is `Morning`, `Afternoon`, `Evening`, or `Night`.
- Optional filenames are `ground.png`, `water.png`, `pond_water.png`, `midground.png`, `foreground.png`, `atmosphere.png`, and `reflections.png`.
- RGBA is required for every optional layer except a period background, which must be opaque unless the artwork contract explicitly calls for transparency. No accidental opaque rectangle is permitted on a depth, lighting, water, vegetation or reflection layer.
- Missing/invalid files fall back independently to the corresponding base layer. A missing period foreground must not suppress the period background or ground.
- All images use nearest-neighbor pixel-art rendering, uniform 1600×900 scaling and frozen cached `BitmapSource` resources.

## Exact path matrix

For each theme `{Theme}` in `Sakura`, `Galaxy`, `Ocean`, `Forest`:

| Asset | Exact path |
|---|---|
| Morning background | `Assets/Worlds/{Theme}/World/world_back_morning.png` |
| Afternoon background | `Assets/Worlds/{Theme}/World/world_back_afternoon.png` |
| Evening background | `Assets/Worlds/{Theme}/World/world_back_evening.png` |
| Night background | `Assets/Worlds/{Theme}/World/world_back_night.png` |
| Ground | `Assets/Worlds/{Theme}/World/Periods/{Period}/ground.png` |
| Water | `Assets/Worlds/{Theme}/World/Periods/{Period}/water.png` |
| Sakura pond water | `Assets/Worlds/Sakura/World/Periods/{Period}/pond_water.png` |
| Midground | `Assets/Worlds/{Theme}/World/Periods/{Period}/midground.png` |
| Foreground | `Assets/Worlds/{Theme}/World/Periods/{Period}/foreground.png` |
| Atmosphere/light | `Assets/Worlds/{Theme}/World/Periods/{Period}/atmosphere.png` |
| Reflections | `Assets/Worlds/{Theme}/World/Periods/{Period}/reflections.png` |

`{Period}` is title-cased in directory names. The period asset set is optional; the base registry paths remain authoritative when a variant is unavailable.

## Layer composition

The shared renderer must compose, in order:

1. Selected period background, or base `World/world_back.png`.
2. Period atmosphere/light, or base atmosphere.
3. Period ground.
4. Pre-midground water/stream where the theme requires it.
5. Period midground.
6. Sakura pond water, then the registered Sakura pond ripple animation.
7. Pre-object depth foreground (Galaxy crystals and any authored pre-object layer).
8. Spirit and environmental sprites.
9. Memory objects and Time Capsules.
10. Post-object foreground occlusion (Ocean coral/decorations and Forest vegetation).
11. Period-specific authored lighting/reflection treatment.
12. Shared jar glass and theme reflections.

Sakura’s pond water is a dedicated `PondWater` layer and must not be represented by the generic post-object foreground slot. Galaxy crystals remain pre-object; Ocean coral/decorations and Forest vegetation remain post-object. The pond ripple sheet remains two 1600×900 frames at 2 FPS, directly over the selected pond water layer.

## Opacity and fallback rules

- Period-authored layers should be composited at their authored alpha. Avoid applying the legacy Sakura overlay over a valid period-specific background.
- If no valid period background exists, the existing Sakura compatibility overlay may remain at opacity `.24`; do not recolor complete remastered backgrounds with it.
- Existing Ocean atmosphere fallback remains `.22`; Forest sunlight fallback remains `.18`; Sakura lantern glow remains `.72` in the Memory Room.
- Period-specific atmosphere/reflection opacity may be authored in the PNG alpha. Any code opacity must be documented in the theme definition and remain subtle.
- Disabled world-time mode uses only base artwork and does not select period variants or apply dynamic period overlays. Fixed mode uses the selected fixed period. Follow-local mode uses the existing 05:00/11:00/17:00/20:00 boundaries.

## Animation and visibility contract

- Environment sprites continue to use the centralized `AnimationClock`; no timer may be created per asset or per memory.
- Period transitions are short crossfades driven by the same clock. Reduced motion, inactive-world and minimized-window states skip transitions.
- Period changes must not recreate Spirits, memory entities, capsule entities or persisted positions.
- Daylight variants may lower firefly visibility through theme data (opacity/count), but must not fabricate alternate sprites.
- All atmosphere, lighting, reflection and environmental animation layers are mouse-transparent.

## Cache contract

- Keep only the active theme and the active/transitioning period full-world layers resident.
- Cache missing paths as failed lookups to avoid repeated decoding attempts.
- Evict successful full-world images from inactive themes/periods after a transition; do not evict images referenced by the current render or frame crop cache.
- Keep sprite-sheet frame crops shared and frozen. Bound or clear theme-specific frame crops when switching themes.
- Never decode from disk/resource on every render frame.

## Sakura production priority

1. Four aligned `world_back_{period}.png` backgrounds with identical tree/pond horizon registration.
2. Four aligned ground and Sakura tree/midground variants that keep all current ground points valid.
3. Four aligned `pond_water.png` variants plus ripple registration at the same pond coordinates.
4. Period-specific atmosphere/light layers that do not flatten the tree, grass or pond detail.
5. Period reflection layers matching the existing glass highlights without opaque borders.
6. Optional foreground/vegetation variants that preserve object visibility and the existing jar silhouette.
7. Visual QA at 100%, 125% and 150% DPI and all four supported window sizes before replacing any existing artwork.

## Authoring acceptance

Overlay every variant against the base in an image editor and verify pixel registration before delivery. Preserve all existing normalized placement points, collision zones, spirit paths, capsule anchors, sprite anchors and 1600×900 canvas boundaries. A replacement fails review if it changes those coordinates, introduces filtering, crops a layer differently, or hides interactive objects through opaque artwork.
