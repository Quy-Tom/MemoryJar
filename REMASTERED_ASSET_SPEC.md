# Memory Jar — Remastered Asset Specification

This is an artwork replacement contract, not an implementation plan. Existing files remain valid inputs and must not be replaced until new artwork is authored and reviewed. All themes use one renderer and one normalized 1600×900 coordinate space.

## Global requirements

- PNG artwork is authored at 1× pixel-art resolution, with nearest-neighbor scaling and no filtering, resampling, or non-uniform stretching.
- Full-world layers are exactly 1600×900. Opaque backgrounds are the back layer; all depth, light, reflection, foreground and object layers use RGBA transparency.
- Full-world layers share identical canvas origin, crop, horizon and jar silhouette. A remastered layer must not change the coordinate meaning of existing persisted normalized positions.
- Important sprite silhouettes keep at least 6 transparent pixels of safe margin. Anchors refer to the source canvas, not visible-pixel bounding-box guesses.
- WPF image resources must remain loadable through `AssetLoader`, frozen after load, cached, and safe when missing. Animation uses the centralized `AnimationClock`; animation layers are mouse-transparent.
- Display scale is the authored pixel size multiplied by the uniform world scale `WorldRect.Width / 1600`. Full-world layers fill the world rect.

## Sakura priority contract

### Shared composition and world layers

These files must be composed on the same 1600×900 canvas, with no independent cropping:

| Path | Canvas/background | Composition and order | Runtime |
|---|---|---|---|
| `Assets/Worlds/Sakura/World/world_back.png` | 1600×900 opaque | Moonlit back wall, distant haze and sky | Draw first; no opacity change |
| `Assets/Worlds/Sakura/World/world_ground.png` | 1600×900 RGBA | Ground, grass, flowers, rocks and walkable surfaces | Above back; object-safe zones must match authored ground |
| `Assets/Worlds/Sakura/World/sakura_tree.png` | 1600×900 RGBA | Cherry tree canopy/trunk depth | Above ground; trunk/canopy alignment must remain fixed |
| `Assets/Worlds/Sakura/World/pond_water.png` | 1600×900 RGBA | Pond water and shoreline | Above ground/tree where authored; no opaque frame around pond |
| `Assets/Worlds/Sakura/World/pond_ripples_sheet.png` | 3200×900 RGBA | Two 1600×900 ripple overlays using identical pond coordinates | 2 frames, 2 FPS, directly over pond water |
| `Assets/Worlds/Sakura/World/glass_reflections.png` | 1600×900 RGBA | Glass highlights and soft reflections | Near-final world layer; never opaque |
| `Assets/Jar/jar_glass_front.png` | 1600×900 RGBA | Shared front glass edge and highlights | Above world objects; must not block hit testing |
| `Assets/Worlds/Sakura/World/{morning,afternoon,evening,night}_overlay.png` | 1600×900 RGBA | Period-specific subtle atmosphere | Above world, opacity about 0.24; no recoloring that destroys authored art |

The remaster must preserve one-to-one pixel alignment between back, ground, tree, pond, ripple and reflection layers. Pond shoreline must remain at the current normalized placement edge points.

### Sakura room

All room files share the 1600×900 artwork space:

- `Assets/Worlds/Sakura/Room/room_back_wall.png` — opaque 1600×900 warm wooden wall; first layer.
- `Assets/Worlds/Sakura/Room/room_lamp_glow.png` — transparent 1600×900 warm bloom; subtle, below interactive jars.
- `Assets/Worlds/Sakura/Room/room_shelves.png` — transparent 1600×900 shelves, brackets and props; jar bottoms must align to authored shelf surfaces.
- `Assets/Worlds/Sakura/Room/lantern_glow_sheet.png` — transparent 1024×256, four 256×256 frames, 4 FPS; centered at `(850,345)`; safe margin 12 px; mouse-transparent.
- `Assets/Worlds/Sakura/Jar/jar_thumbnail.png` — transparent 320×360; collectible jar portrait with no baked UI text; display approximately 150×168 in the shelf slot, preserving aspect ratio.

### Sakura characters and effects

- `Assets/Characters/rabbit_sheet.png` — 1536×192, eight 192×192 frames, 6 FPS, feet anchor `(0.50,0.88)`. Frames 0–1 idle, 2–3 walk, frame 4 hop, frame 5 blink, frames 6–7 sit. Each pose must keep feet on the same baseline; facing direction is a horizontal flip around the anchor.
- `Assets/Characters/rabbit_spirit_actions_sheet.png` — same canvas/frame/anchor/FPS. Frames 0–1 happy, 2–3 celebrate, 4–5 sleep, 6–7 explore. Action effects must remain inside frame safe margins.
- `Assets/Effects/petals_sheet.png` — 1024×128, eight 128×128 frames, 10 FPS, center anchor `(0.50,0.50)`, display scale 0.27; no opaque background.
- `Assets/Effects/fireflies_sheet.png` — 384×64, six 64×64 frames, 8 FPS, center anchor `(0.50,0.50)`, display scale 0.18 ambient / 0.46 Sakura Peace memory; memory and ambient hit regions must remain separate.
- `Assets/Effects/memory_rain_glow.png` — 256×256 RGBA, center anchor `(0.50,0.50)`, decoration only, never interactive.

### Sakura memory and capsule objects

All are transparent, single-frame PNGs. Use the specified native canvas and normalized anchor; display at native pixels multiplied by uniform world scale.

| Path | Size | Emotion/use | Anchor and zone |
|---|---:|---|---|
| `Assets/Memories/Sakura/crystal_droplet.png` | 96×96 | Sadness | `(0.50,0.72)`, pond edge or ground |
| `Assets/Memories/Sakura/seedling.png` | 128×128 | Hope | `(0.50,0.90)`, ground |
| `Assets/Memories/Sakura/golden_star.png` | 96×96 | Gratitude | `(0.50,0.50)`, airborne |
| `Assets/Memories/Sakura/small_stone.png` | 96×96 | Neutral | `(0.50,0.88)`, ground |
| petal sheet | 128×128 frame | Happiness/Love | center anchor, authored ground presentation |
| firefly sheet | 64×64 frame | Peace | center anchor, airborne |
| `Assets/Worlds/Sakura/Objects/time_capsule_sealed.png` | 128×160 | sealed capsule | `(0.50,0.92)`, ground |
| `Assets/Worlds/Sakura/Objects/time_capsule_open.png` | 128×160 | opened capsule | `(0.50,0.92)`, ground |

## Other supported themes

Each theme keeps the same contract: `World/world_back.png` is opaque 1600×900; all other listed world layers are 1600×900 RGBA and share the same canvas. The registry’s existing layer order, placement zones, capsule anchors, 192×192 spirit sheets and 6 FPS action mapping remain authoritative.

- **Galaxy:** `Worlds/Galaxy/World/{world_back,nebula,world_islands,crystals,glass_reflections}.png`; `Effects/Galaxy/stars_sheet.png` 1024×128, 8×128×128 at 6 FPS; `shooting_stars_sheet.png` 1536×128, 12×128×128 at 8 FPS; seven files under `Memories/Galaxy/` as currently documented; `Jar/jar_thumbnail.png`; sealed/open 128×160 capsules; `cat_sheet.png` and `cat_spirit_actions_sheet.png` 8×192×192 at 6 FPS, anchor `(0.50,0.88)`.
- **Ocean:** `Worlds/Ocean/World/{world_back,underwater_light_rays,seabed,coral_reef,foreground_decorations,glass_reflections}.png`; bubbles 768×96, 8×96×96 at 8 FPS; fish 1536×128, 8×192×128 at 6 FPS; jellyfish 768×128, 6×128×128 at 5 FPS; seven files under `Memories/Ocean/`; 320×360 thumbnail; 128×160 capsules; turtle base/action sheets 8×192×192 at 6 FPS, anchor `(0.50,0.88)`.
- **Forest:** `Worlds/Forest/World/{world_back,sunlight_overlay,ground,waterfall_stream,ancient_trees,foreground_vegetation,glass_reflections}.png`; leaves 1024×128, 8×128×128 at 10 FPS; butterflies 768×96, 6×128×96 at 6 FPS; fireflies 384×64, 6×64×64 at 8 FPS; seven files under `Memories/Forest/`; 320×360 thumbnail; 128×160 capsules; fox base/action sheets 8×192×192 at 6 FPS, anchor `(0.50,0.88)`.

The exact existing path inventory and current file sizes are in `ASSET_AUDIT.md`; replacement artwork must preserve those path contracts or update the registry and this document together.

## Remaster acceptance checks

1. Overlay every layer at 100% in the same coordinate space and verify horizon, pond/stream/island edges and foreground occlusion.
2. Verify alpha at the canvas edges; no unintended opaque rectangle is allowed on an RGBA layer.
3. Crop every sprite frame independently and inspect neighboring-frame bleed, feet baseline, safe margins and anchor alignment.
4. Verify all display scales at 100%, 125% and 150% DPI and at 1024×768, 1280×720, 1366×768 and 1920×1080.
5. Verify all animation layers pause when inactive/minimized and never intercept mouse input.
6. Preserve persisted normalized memory/capsule positions and do not move user data during an artwork remaster.

## Phase 8.1.0b atmosphere extension

Each supported theme may provide these optional period backgrounds:

- `Assets/Worlds/Sakura/World/world_back_morning.png`
- `Assets/Worlds/Sakura/World/world_back_afternoon.png`
- `Assets/Worlds/Sakura/World/world_back_evening.png`
- `Assets/Worlds/Sakura/World/world_back_night.png`
- The equivalent `Worlds/Galaxy/`, `Worlds/Ocean/`, and `Worlds/Forest/` paths.

Optional aligned period layers are `Assets/Worlds/{Theme}/World/Periods/{Period}/{ground,water,midground,foreground,atmosphere,reflections}.png`; Sakura additionally supports `pond_water.png`. Every file is 1600×900, shares the base canvas registration, and falls back independently to the corresponding base layer. See `ATMOSPHERE_ASSET_SPEC.md` for the full path matrix.

The authoritative shared render order is: period/base background, atmosphere, ground, pre-midground water, midground, Sakura pond water, Sakura ripples, pre-object foreground depth, Spirit/environment, memories/capsules, post-object foreground occlusion, period lighting/reflections, jar glass, and final theme reflections. Galaxy crystals remain pre-object; Ocean coral/decorations and Forest vegetation remain post-object. Existing normalized coordinates and anchors are unchanged.

The authoritative Spirit mapping in the current controller is: base idle `0–1`, walk/swim `0–3`, hop `2–3`, blink `4–5`, sit/rest `6–7`; action sheet Happy `0–1`, Celebrate `2–3`, Sleep `4–5`, Explore `6–7`. All sheets are eight 192×192 frames at 6 FPS with feet anchor `(0.50,0.88)`. Period changes must not recreate the controller or entity state.
