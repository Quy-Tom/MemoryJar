# World Rendering Audit — Phase 8.1.7

## Confirmed rendering pipeline

`SakuraJarWorldControl.OnRender` calculates one uniform `WorldRect` using the
1600×900 aspect ratio. Every full-canvas layer is drawn into that same rect and
clipped to the control bounds. The control sets `BitmapScalingMode.NearestNeighbor`;
`AssetLoader` decodes each image once with `BitmapCacheOption.OnLoad`, freezes it,
and caches both successful and failed loads. No `DecodePixelWidth` or
`DecodePixelHeight` is configured, so authored 1600×900 layers are not decoded
at a smaller size before being scaled.

The final order is:

1. Period/base background.
2. Atmosphere/light.
3. Ground.
4. Water/stream.
5. Midground.
6. Sakura pond water and ripple animation.
7. Pre-object foreground (Galaxy).
8. Spirit and environmental sprites.
9. Memory objects and Time Capsules.
10. Post-object foreground (Ocean and Forest).
11. Legacy Sakura period overlay when no period background exists.
12. Shared jar glass if its registered path resolves.
13. Theme reflections.

All animation is driven by the shared `AnimationClock`; inactive controls do not
advance their elapsed time and unloaded controls unsubscribe from the clock.

## Ocean asset inventory and resolved paths

The 20 supplied Ocean period assets were checked: all are 1600×900. The four
`world_back_{morning,afternoon,evening,night}.png` files are RGB opaque PNGs.
The sixteen period `ground`, `midground`, `foreground` and `atmosphere` files
are RGBA PNGs. The registry resolves them as follows:

| Render role | Period path | Independent fallback | Runtime opacity/order |
|---|---|---|---|
| Background | `Worlds/Ocean/World/world_back_{period}.png` | `world_back.png` | 1, first |
| Atmosphere | `Worlds/Ocean/World/Periods/{Period}/atmosphere.png` | `underwater_light_rays.png` | `.22`, before terrain |
| Ground | `.../Periods/{Period}/ground.png` | `seabed.png` | 1 |
| Midground | `.../Periods/{Period}/midground.png` | `coral_reef.png` | 1 |
| Foreground | `.../Periods/{Period}/foreground.png` | `foreground_decorations.png` | 1, after objects |
| Reflections | no supplied period variant | `glass_reflections.png` | `.42`, after glass |

The `.22` atmosphere value is intentional: pixel inspection found the supplied
Morning atmosphere has alpha values 78–255 with mean alpha about 240/255, so
compositing it at 1 made it behave like a nearly opaque dark-blue wash. The
Ocean reflection layer has alpha values 0–255 with mean alpha about 153/255;
`.42` prevents its bright rim from overpowering the world.

## Confirmed root causes

- Morning's bright background was not the primary problem. The full-canvas
  period atmosphere was composited at opacity 1 and darkened/flattened the
  scene.
- Ocean reflections were drawn at full opacity despite being a dense RGBA
  full-canvas layer, producing thick bright glass edges.
- The supplied artwork itself has intentionally blocky pixel-art detail. The
  1600×900 canvas does not imply 1600×900 native detail; visual inspection shows
  enlarged pixel clusters in the background and layers. No artificial sharpening
  or upscaling was added.
- Before Phase 8.1.8, `AssetCatalog.JarGlass` referenced a missing Sakura path
  and the shared glass failed independently. The replacement generic sparse
  glass is now registered as `Jar/jar_glass_front.png`; it is not the source of
  the Ocean darkening and remains subtle beneath the theme reflection layer.

## Sprite and interaction rendering

Spirit sheets are cropped to their declared 192×192 frames and drawn with the
theme anchor. Ocean Bubbles uses the theme display scale `1.35`; Ocean memory
objects use registry-owned scales `1.35` or `1.45` according to source size.
Memory and capsule hit regions are built from the same displayed bounds, so the
visibility adjustment does not change normalized persisted positions.

## Diagnostics and limitations

Layer isolation was performed from the renderer order, source paths, decoded
dimensions, alpha statistics and isolated asset inspection; no diagnostic
controls were exposed in the production UI. Automated source/resource checks
cannot prove the final appearance at every DPI. Desktop visual verification of
all 16 theme/period combinations remains outstanding.

Remaining artwork limitations are recorded in `PHASE8_BACKLOG.md`: the Ocean
source has low-detail pixel clusters at full canvas size. Desktop glass and
period visual QA remains outstanding.

## Phase 8.1.8 replacement integration correction

The previous audit described the pre-replacement atmosphere/reflection files.
The supplied replacement set is now verified at 13/13 paths: one shared glass,
eight Galaxy/Ocean period atmosphere masks and four theme reflection layers.
All are 1600×900 RGBA PNGs.

The replacement atmosphere masks are sparse: Galaxy alpha means are about
12–24/255 and Ocean alpha means about 2–12/255. They are therefore rendered at
authored opacity `1`; applying the old Ocean fallback `.22` to them would make
the lighting disappear. The old `.22` value remains only when Ocean falls back
to `underwater_light_rays.png`.

The replacement reflection masks are edge-masked and sparse. Ocean now uses
reflection opacity `1`; its replacement mean alpha is about 7/255. The shared
glass replacement has alpha mean about 0.7/255 and max 55/255, so it is safe to
enable at the existing layer position without producing a duplicate opaque rim.
`AssetCatalog.JarGlass` now resolves `Jar/jar_glass_front.png`.

Forest's 24 period replacements are now at the runtime contract paths. Their
four backgrounds are RGB opaque and their twenty ground/water/midground/
foreground/atmosphere layers are RGBA, all 1600×900. Period atmosphere alpha
means range from approximately 9.7 to 28/255, so Forest follows the same rule
as the replacement Ocean masks: period files render at authored opacity `1`,
while the legacy `sunlight_overlay.png` fallback remains `.18`.
