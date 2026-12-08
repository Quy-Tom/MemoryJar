# Sakura Jar asset specification

## Phase 5 artwork integration

The supplied Sakura Phase 5 assets are integrated:

- `Assets/Worlds/Sakura/Objects/time_capsule_sealed.png` — 128x160 px RGBA, sealed glass capsule with visible lock, ground anchor `(0.50, 0.92)`.
- `Assets/Worlds/Sakura/Objects/time_capsule_open.png` — 128x160 px RGBA, opened capsule, ground anchor `(0.50, 0.92)`.
- Optional `time_capsule_sheet.png` — 256x160 px, two horizontal 128x160 frames in sealed/open order.

Capsules use the existing Sakura ground placement zones and a 0.095 normalized collision radius. Sealed/open artwork is selected from OpenedAtUtc; the 128x160 images use ground anchor (0.50, 0.92) and nearest-neighbor scaling.

Assets/Effects/memory_rain_glow.png is integrated as a 256x256 RGBA non-interactive world decoration with centered anchor (0.50, 0.50).

morning_overlay.png, afternoon_overlay.png, evening_overlay.png, and night_overlay.png are integrated as subtle 1600x900 RGBA overlays selected by WorldTimeService. Existing artwork remains unchanged when an asset is unavailable.

## Phase 6.1 Galaxy World asset contract

Galaxy uses the same 1600x900 normalized artwork coordinate space and the existing cached AssetLoader. All files below must be authored PNGs, exported at 1x pixel-art resolution, with transparent alpha unless marked opaque. Missing files are ignored safely; no geometric or procedural replacement art is considered final.

Layer order:
1. Assets/Worlds/Galaxy/World/world_back.png — 1600x900 opaque deep purple/blue nebula background.
2. Assets/Worlds/Galaxy/World/nebula.png — 1600x900 RGBA distant nebula and atmospheric color.
3. Assets/Worlds/Galaxy/World/world_islands.png — 1600x900 RGBA floating island surfaces; ground silhouettes must occupy the lower island bands.
4. Assets/Worlds/Galaxy/World/crystals.png — 1600x900 RGBA glowing crystal clusters and foreground depth.
5. Assets/Effects/Galaxy/stars_sheet.png — 1024x128 RGBA, 8 horizontal 128x128 frames, 6 FPS, center anchor (0.50,0.50).
6. Assets/Effects/Galaxy/shooting_stars_sheet.png — 1536x128 RGBA, 12 horizontal 128x128 frames, 8 FPS, center anchor (0.50,0.50).
7. Assets/Worlds/Galaxy/World/glass_reflections.png — 1600x900 RGBA glass highlights, never opaque.

Jar and capsule art:
- Assets/Worlds/Galaxy/Jar/jar_thumbnail.png — 320x360 RGBA collectible jar portrait.
- Assets/Worlds/Galaxy/Objects/time_capsule_sealed.png — 128x160 RGBA, ground anchor (0.50,0.92).
- Assets/Worlds/Galaxy/Objects/time_capsule_open.png — 128x160 RGBA, ground anchor (0.50,0.92).

Galaxy memory objects:
- Memories/Galaxy/luminous_star.png — 96x96 RGBA, airborne center anchor (0.50,0.50), Happiness.
- Memories/Galaxy/pink_nebula_crystal.png — 128x128 RGBA, ground anchor (0.50,0.88), Love.
- Memories/Galaxy/crescent_moon.png — 96x96 RGBA, airborne center anchor (0.50,0.50), Peace.
- Memories/Galaxy/blue_crystal.png — 96x96 RGBA, ground anchor (0.50,0.88), Sadness.
- Memories/Galaxy/miniature_planet.png — 128x128 RGBA, ground anchor (0.50,0.88), Hope.
- Memories/Galaxy/golden_star.png — 96x96 RGBA, airborne center anchor (0.50,0.50), Gratitude.
- Memories/Galaxy/meteorite.png — 96x96 RGBA, ground anchor (0.50,0.88), Neutral.

Galaxy spirit:
- Assets/Characters/cat_sheet.png — 1536x192 RGBA, 8 horizontal 192x192 frames, 6 FPS, feet anchor (0.50,0.88), idle/walk/hop/blink/sit.
- Assets/Characters/cat_spirit_actions_sheet.png — 1536x192 RGBA, 8 horizontal 192x192 frames, 6 FPS; frames 0-1 Happy, 2-3 Celebrate, 4-5 Sleep, 6-7 Explore.

Galaxy placement zones use predefined normalized points on floating islands: ground y approximately 0.70..0.86, airborne y approximately 0.18..0.56, island-edge y approximately 0.64..0.72. Collision radius is 0.095 normalized units. Display sizes are native pixel dimensions multiplied by the preserved 1600x900 world scale.

### Phase 6.1 supplied asset verification

## Phase 6.2 Ocean Jar asset contract

Ocean uses the shared 1600x900 coordinate space, cached AssetLoader and centralized AnimationClock. All files below are authored PNG requirements; missing files are skipped safely.

Layer order: world_back.png (1600x900 opaque), underwater_light_rays.png (1600x900 RGBA), seabed.png (1600x900 RGBA), coral_reef.png (1600x900 RGBA), bubbles_sheet.png (768x96 RGBA, 8x 96x96 frames at 8 FPS), fish_sheet.png (1536x128 RGBA, 8x 192x128 frames at 6 FPS), jellyfish_sheet.png (768x128 RGBA, 6x 128x128 frames at 5 FPS), foreground_decorations.png (1600x900 RGBA), glass_reflections.png (1600x900 RGBA).

Required paths:
- Assets/Worlds/Ocean/World/world_back.png
- Assets/Worlds/Ocean/World/underwater_light_rays.png
- Assets/Worlds/Ocean/World/seabed.png
- Assets/Worlds/Ocean/World/coral_reef.png
- Assets/Worlds/Ocean/World/foreground_decorations.png
- Assets/Worlds/Ocean/World/glass_reflections.png
- Assets/Effects/Ocean/bubbles_sheet.png
- Assets/Effects/Ocean/fish_sheet.png
- Assets/Effects/Ocean/jellyfish_sheet.png
- Assets/Worlds/Ocean/Jar/jar_thumbnail.png (320x360 RGBA)
- Assets/Worlds/Ocean/Objects/time_capsule_sealed.png and time_capsule_open.png (128x160 RGBA, ground anchor 0.50,0.92)

Memory objects under Assets/Memories/Ocean/: golden_coral.png (128x128), pink_pearl.png (96x96), glowing_jellyfish.png (96x96), blue_seashell.png (96x96), coral_seedling.png (128x128), golden_pearl.png (96x96), sea_stone.png (96x96). Ground anchors are 0.50,0.88; glowing_jellyfish and golden_pearl use airborne center anchor 0.50,0.50.

Turtle sprites: Assets/Characters/turtle_sheet.png and turtle_spirit_actions_sheet.png, each 1536x192 RGBA with eight 192x192 frames, 6 FPS, anchor 0.50,0.88. Actions use frames 0-1 Happy, 2-3 Celebrate, 4-5 Sleep, 6-7 Explore.

Ocean placement points align to seabed y 0.72..0.88, swimming region y 0.20..0.68 and reef edges y 0.64..0.75, with 0.095 normalized collision radius. Ground objects/capsules use seabed or reef points; aquatic objects use swimming points.

### Phase 6.2 supplied asset verification

All 21 supplied Ocean assets are present and loadable through the existing AssetLoader. Verified dimensions and pixel formats:
- `world_back.png` is 1600x900 opaque Bgr24.
- `underwater_light_rays.png`, `seabed.png`, `coral_reef.png`, `foreground_decorations.png` and `glass_reflections.png` are 1600x900 Bgra32 with alpha.
- `bubbles_sheet.png` is 768x96 with 8 transparent 96x96 frames; `fish_sheet.png` is 1536x128 with 8 transparent 192x128 frames; `jellyfish_sheet.png` is 768x128 with 6 transparent 128x128 frames.
- Ocean jar thumbnail is 320x360; sealed/open capsules are 128x160; all are Bgra32 with alpha.
- Seven Ocean memory sprites are present at their specified dimensions and Bgra32 alpha format.
- `turtle_sheet.png` and `turtle_spirit_actions_sheet.png` are 1536x192 Bgra32 sheets with 8 transparent 192x192 frames. Alpha bounds preserve the documented feet anchor; the action sheet's frame 7 has an authored silhouette extending higher than the other action frames and should be reviewed in Phase 8.

The renderer draws the Ocean layers in back, subtle light-ray overlay, seabed, reef, animated environment, memory/capsule, foreground decoration, period/glass/reflection order. Light rays use low opacity and all drawn animation layers are non-interactive. Nearest-neighbor scaling, cached crops and the centralized AnimationClock are reused.

## Phase 6.3 Forest Jar asset contract

Forest uses the shared 1600x900 normalized artwork coordinate space, cached AssetLoader and centralized AnimationClock. All files are authored PNG requirements; transparent layers and sprites use RGBA/Bgra32 alpha, while `world_back.png` may be opaque. Missing assets are skipped safely and are never replaced with procedural geometry.

Layer order:
1. `Assets/Worlds/Forest/World/world_back.png` — 1600x900 opaque enchanted woodland background.
2. `Assets/Worlds/Forest/World/sunlight_overlay.png` — 1600x900 RGBA warm canopy light, subtle opacity, non-interactive.
3. `Assets/Worlds/Forest/World/ground.png` — 1600x900 RGBA mossy ground and valid walkable surfaces.
4. `Assets/Worlds/Forest/World/waterfall_stream.png` — 1600x900 RGBA waterfall and stream layer, behind objects.
5. `Assets/Worlds/Forest/World/ancient_trees.png` — 1600x900 RGBA tree trunks/canopy and depth.
6. `Assets/Worlds/Forest/World/foreground_vegetation.png` — 1600x900 RGBA foreground leaves/grass for occlusion.
7. `Assets/Worlds/Forest/World/glass_reflections.png` — 1600x900 RGBA transparent jar highlights.

Environmental animation assets:
- `Assets/Effects/Forest/leaves_sheet.png` — 1024x128 RGBA, 8 horizontal 128x128 frames, 10 FPS, center anchor `(0.50,0.50)`, display scale 0.27 of preserved world scale.
- `Assets/Effects/Forest/butterflies_sheet.png` — 768x96 RGBA, 6 horizontal 128x96 frames, 6 FPS, center anchor `(0.50,0.50)`, display scale 0.34.
- `Assets/Effects/Forest/fireflies_sheet.png` — 384x64 RGBA, 6 horizontal 64x64 frames, 8 FPS, center anchor `(0.50,0.50)`, display scale 0.30.

Jar and capsules:
- `Assets/Worlds/Forest/Jar/jar_thumbnail.png` — 320x360 RGBA.
- `Assets/Worlds/Forest/Objects/time_capsule_sealed.png` and `time_capsule_open.png` — each 128x160 RGBA, ground anchor `(0.50,0.92)`, nearest-neighbor display at native world scale.

Forest memory objects under `Assets/Memories/Forest/`:
- `sunflower.png` — 128x128 RGBA, ground anchor `(0.50,0.88)`, Happiness.
- `wild_rose.png` — 96x96 RGBA, ground anchor `(0.50,0.88)`, Love.
- `glowing_butterfly.png` — 96x96 RGBA, airborne center anchor `(0.50,0.50)`, Peace.
- `dewdrop.png` — 96x96 RGBA, forest-edge anchor `(0.50,0.72)`, Sadness.
- `oak_seedling.png` — 128x128 RGBA, ground anchor `(0.50,0.88)`, Hope.
- `golden_mushroom.png` — 96x96 RGBA, ground anchor `(0.50,0.88)`, Gratitude.
- `acorn.png` — 96x96 RGBA, ground anchor `(0.50,0.88)`, Neutral.

Memory sprites and spirit frames render at their specified native pixel dimensions multiplied by the preserved 1600x900 world scale; no smoothing or distortion is permitted.

Forest spirit:
- `Assets/Characters/fox_sheet.png` and `fox_spirit_actions_sheet.png` — each 1536x192 RGBA, 8 horizontal 192x192 frames, 6 FPS, feet anchor `(0.50,0.88)`. Base sheet frames support idle/walk/hop/blink/sit; action sheet frames 0–1 Happy, 2–3 Celebrate, 4–5 Sleep, 6–7 Explore. Tail movement must be authored in the frames; the renderer does not fabricate it.

Forest placement zones use predefined authored-aligned points: ground y approximately 0.70..0.88, airborne y approximately 0.18..0.60, forest edges y approximately 0.60..0.75. Ground objects, capsules and Maple use ground/edge points; only `glowing_butterfly` uses airborne points. Collision radius is 0.095 normalized units. All sprites preserve nearest-neighbor scaling and do not intercept mouse input.

### Phase 6.3 supplied asset verification

All 22 supplied Forest PNG assets are present and loadable through the existing AssetLoader. Verified dimensions and formats:
- `world_back.png` is 1600x900 opaque Bgr24.
- `sunlight_overlay.png`, `ground.png`, `waterfall_stream.png`, `ancient_trees.png`, `foreground_vegetation.png` and `glass_reflections.png` are 1600x900 Bgra32 with alpha. `glass_reflections.png` is transparent and does not contain opaque pixels.
- `leaves_sheet.png` is 1024x128 with 8 transparent 128x128 frames; `butterflies_sheet.png` is 768x96 with 6 transparent 128x96 frames; `fireflies_sheet.png` is 384x64 with 6 transparent 64x64 frames.
- The Forest thumbnail is 320x360; sealed/open capsules are 128x160; memory objects match the specified 96x96 or 128x128 dimensions. All are Bgra32 with non-empty alpha content.
- `fox_sheet.png` and `fox_spirit_actions_sheet.png` are 1536x192 Bgra32 sheets with 8 transparent 192x192 frames. Alpha bounds end at y=167 for every frame and show no neighboring-frame bleed, preserving feet anchor `(0.50,0.88)`. Authored action props (sleep Zs, happy effects and explore props) remain intact.

The renderer uses the Forest layer order, applies sunlight at low opacity, draws animated leaves/butterflies/fireflies through the shared AnimationClock, and draws foreground vegetation after objects for occlusion. Forest placement validation includes normalized exclusion rectangles for the central stream/waterfall and large tree-trunk area in addition to collision-radius checks; existing invalid positions are migrated once through the normal persistence path.

## Phase 7.1 audio asset contract

Audio is optional and fail-silent. The application uses native WPF `MediaPlayer`; no commercial music or external audio dependency is bundled. Audio resources are loaded on demand from WPF resources and released when themes change or the application exits.

Theme loops:
- `Assets/Audio/Sakura/background.mp3` — original/licensed stereo music, 2–5 minutes, seamless loop, 44.1 kHz, normalized to approximately -14 LUFS.
- `Assets/Audio/Sakura/ambience.wav` — original/licensed garden ambience, 30–120 seconds, seamless loop, 44.1 kHz, normalized below music.
- `Assets/Audio/Galaxy/background.mp3`, `Assets/Audio/Galaxy/ambience.wav` — same requirements for Galaxy.
- `Assets/Audio/Ocean/background.mp3`, `Assets/Audio/Ocean/ambience.wav` — same requirements for Ocean.
- `Assets/Audio/Forest/background.mp3`, `Assets/Audio/Forest/ambience.wav` — same requirements for Forest.

Optional Spirit sounds:
- `Assets/Audio/Sakura/spirit_rabbit.wav`
- `Assets/Audio/Galaxy/spirit_cat.wav`
- `Assets/Audio/Ocean/spirit_turtle.wav`
- `Assets/Audio/Forest/spirit_fox.wav`

Spirit sounds should be original/licensed, short one-shot WAV files of 0.2–2 seconds, 44.1 kHz, normalized below the interaction effects channel. Shared one-shot effects are:
- `Assets/Audio/Interactions/jar_open.wav`
- `Assets/Audio/Interactions/memory_create.wav`
- `Assets/Audio/Interactions/spirit_interaction.wav`
- `Assets/Audio/Interactions/capsule_open.wav`
- `Assets/Audio/Interactions/memory_rain.wav`
- `Assets/Audio/Interactions/jar_transition.wav`

Interaction effects should be 0.1–1.5 seconds, 44.1 kHz WAV, with short silence tails and no clipping. Missing or invalid files produce silence and never block persistence or startup. Effective volume is master volume multiplied by the selected channel volume; global mute sets effective playback volume to zero without changing saved channel values.

### Phase 7.1 supplied audio verification

All 18 supplied files are present at the documented paths. WAV files decode as PCM 44.1 kHz, mono, 16-bit: ambience files are 40.00 seconds, Spirit files are 0.65 seconds, and each interaction effect is 1.00 second. All four MP3 background files successfully raised WPF `MediaPlayer.MediaOpened` and reported a duration of 128.05 seconds. The files are included as WPF `Resource` items by the project file, and the runtime resolver uses the matching `pack://application:,,,/MemoryJar;component/Assets/...` URI.

The current supplied music/ambience assets are technically loopable through `MediaPlayer.MediaEnded`, but seamlessness and loudness balance still require human listening QA. No temporary extracted audio files are created by the application.
The supplied Galaxy set contains 19 PNGs and is integrated through AssetCatalog/WorldThemeRegistry: 5 world layers, 2 environmental sheets, 7 memory objects, 2 capsule images, 1 jar thumbnail, and 2 cat sheets.
Verified dimensions and pixel formats:
- World layers: world_back.png is 1600x900 opaque Bgr24; nebula.png, world_islands.png, crystals.png and glass_reflections.png are 1600x900 Bgra32 with alpha.
- Effects: stars_sheet.png is 1024x128 (8x 128x128); shooting_stars_sheet.png is 1536x128 (12x 128x128); both are Bgra32 with transparent pixels.
- Memory objects: luminous_star, crescent_moon, golden_star, blue_crystal and meteorite are 96x96; pink_nebula_crystal and miniature_planet are 128x128; all are Bgra32 with alpha.
- Jar/capsules: jar_thumbnail.png is 320x360; both capsule images are 128x160; all are Bgra32 with alpha.
- Cat sheets: cat_sheet.png and cat_spirit_actions_sheet.png are 1536x192, 8x 192x192 frames, Bgra32 with transparent pixels.
Cat alpha-bound inspection found no frame bleed. Opaque content ends at y=167 or y=168 in every frame; the shared feet anchor remains (0.50,0.88). Frames ending at y=167 have a one-pixel authored silhouette variation and are not altered by the renderer.

Phase 2 includes the production renderer and asset contract. Original artwork can be dropped into `Assets/` without changing the renderer. All PNGs should use transparent backgrounds where noted, be exported at 1x pixel-art resolution, and use nearest-neighbor scaling in the application.

## Layer order

The renderer draws these layers back-to-front:

1. `Worlds/Sakura/World/world_back.png` — 1600×900, opaque twilight gradient, distant hills and atmospheric haze.
2. `Worlds/Sakura/World/world_ground.png` — 1600×900, transparent foreground grass, soil, flowers and rocks.
3. `Worlds/Sakura/World/sakura_tree.png` — 1600×900, transparent tree canopy and trunk; anchor at `(0.33, 0.30)`.
4. `Worlds/Sakura/World/pond_water.png` — 1600×900, transparent pond surface and shoreline; anchor at `(0.68, 0.70)`.
5. `Characters/rabbit_sheet.png` — 1536×192 px, 8 frames of 192×192; transparent.
6. `Effects/fireflies_sheet.png` — 384×64 px, 6 frames of 64×64; transparent.
7. `Effects/petals_sheet.png` — 1024×128 px, 8 frames of 128×128; transparent.
8. `Jar/jar_glass_front.png` — 1600×900, transparent glass rim, refraction and lower reflection.
9. `Worlds/Sakura/World/glass_reflections.png` — 1600×900, transparent soft highlights; never opaque over the world.

Room assets:

- `Worlds/Sakura/Room/room_back_wall.png` — 1600×900, warm wood wall and soft vignette.
- `Worlds/Sakura/Room/room_shelves.png` — 1600×900, transparent shelves, brackets and small props.
- `Worlds/Sakura/Room/room_lamp_glow.png` — 1600×900, transparent warm light bloom.
- `Worlds/Sakura/Jar/jar_thumbnail.png` — 320×360, transparent collectible jar portrait.

## Animation specifications

- Rabbit: 8 frames at 192×192. Frames 0–3 idle/walk cycle, 4–5 blink, 6–7 sit. Target 6 FPS. Anchor feet at `(0.50, 0.88)`.
- Fireflies: 6 frames at 64×64. Slow glow cycle at 8 FPS. Anchor center at `(0.50, 0.50)`.
- Petals: 8 frames at 128×128. Wind drift/rotation at 10 FPS. Anchor center at `(0.50, 0.50)`.
- Pond: author as a layered 1600×900 image with a subtle two-frame ripple variant if needed; the renderer will keep the water layer independent for future motion.

Avoid baked-in text, UI, or opaque backgrounds in character/effect sheets. Keep important silhouettes within a 6 px transparent safety margin. The Sakura assets described here are now integrated; missing assets for future themes continue to render as empty layers until supplied.

## Phase 3 memory object assets

The current renderer reuses the supplied petal and firefly sheets for Sakura flowers, pink flowers, and peace memories. The following authored PNGs are the remaining dedicated Sakura object assets; they are intentionally not replaced by procedural geometry:

- `Assets/Memories/Sakura/crystal_droplet.png` — 96×96, transparent crystal droplet, anchor center `(0.50, 0.72)`.
- `Assets/Memories/Sakura/seedling.png` — 128×128, transparent seedling, anchor feet `(0.50, 0.90)`.
- `Assets/Memories/Sakura/golden_star.png` — 96×96, transparent warm star, anchor center `(0.50, 0.50)`.
- `Assets/Memories/Sakura/small_stone.png` — 96×96, transparent hand-painted stone, anchor ground `(0.50, 0.88)`.

Memory objects use normalized coordinates in the jar world. The persistence layer chooses deterministic Sakura placement zones and rejects candidates within 0.095 normalized units of an existing object. Positions are not regenerated after restart.

### Sakura placement contract

Normalized coordinates use the 1600x900 world artwork space. Ground-anchored objects (seedlings, both flower variants, and stones) are restricted to the lower grass/soil bands at approximately `y=0.64..0.93`, with the pond interior excluded. Crystal droplets may use the pond shoreline band (`y=0.63..0.74`) or dry ground. Fireflies and golden stars use the open-air band at approximately `y=0.14..0.56`. A 0.095 normalized collision radius is applied after accounting for the rendered sprite bounds. Existing positions are preserved when they satisfy the object-specific zone; invalid legacy positions are migrated once and persisted. Dragged objects must remain in the same zone.

The rabbit uses `rabbit_sheet.png` as an 8-frame horizontal 192x192 sheet. Inspection found no neighboring-frame bleed or clipped alpha; opaque feet consistently end near source row 168, matching the documented `(0.50, 0.88)` feet anchor. Its procedural path remains limited to the lower ground path until authored path artwork is supplied.

## Phase 3.2 optional environmental assets

- `Assets/Worlds/Sakura/World/pond_ripples_sheet.png` — integrated 2-frame 3200×900 transparent overlay, cropped as two 1600×900 frames at 2 FPS directly above `pond_water.png`.
- `Assets/Worlds/Sakura/Room/lantern_glow_sheet.png` — integrated 4-frame 1024×256 transparent overlay, cropped as four 256×256 frames at 4 FPS and centered at `(850,345)` in the 1600×900 room artwork space.

## Phase 4 spirit asset contract

The supplied `Assets/Characters/rabbit_sheet.png` and `Assets/Characters/rabbit_spirit_actions_sheet.png` are both 1536×192 PNG sheets with eight horizontal 192×192 frames, transparent backgrounds, and feet anchor `(0.50,0.88)`. Both use nearest-neighbor rendering and 6 FPS playback.

`rabbit_sheet.png` is used for idle, walk, hop, blink, and sit. `rabbit_spirit_actions_sheet.png` is used for authored action states: frames 0–1 happy, 2–3 celebrate, 4–5 sleep, and 6–7 explore. Direction is rendered by horizontal flipping around the feet anchor. No procedural or replacement artwork is used.
## Phase 7.3 sharing assets

No new artwork is required for connected jars or gifting. Import/export reuses the existing theme artwork already installed with the application. A `.memoryjar` package intentionally excludes application artwork and audio so it remains small, portable, and safe to open on another installation. Missing local photo attachments are treated as invalid package data rather than silently substituted.

