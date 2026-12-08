# Phase 8.1.0 — Asset Audit

Audit date: 2026-12-07. Scope: every file below `Assets/`; no files were deleted, rewritten, or copied into user data.

Phase 8.1.2 update: 16 Sakura period assets and 16 Galaxy period assets are included after the original audit. The current PNG total is 122.

Galaxy period integration audit: `world_back_morning.png`, `world_back_afternoon.png`, `world_back_evening.png` and `world_back_night.png` are 1600×900 opaque PNGs. `Periods/{Morning,Afternoon,Evening,Night}/{ground,atmosphere,foreground}.png` are 1600×900 RGBA PNGs with transparent pixels. All 16 exact paths load successfully. Runtime mapping is background → ground/world islands → atmosphere/nebula → foreground/crystals before objects; missing variants fall back independently to the base layers.

## Executive findings

- 122 PNG files and 18 audio files are present.
- All PNGs decoded successfully. 86 are `Format32bppArgb` with alpha; the four opaque backgrounds (`Sakura`, `Galaxy`, `Ocean`, `Forest` `World/world_back.png`) are `Format24bppRgb` as expected. The Sakura room wall is also opaque `Format24bppRgb`.
- No duplicate whole-file SHA-256 hashes were found.
- No missing paths were found for the four registered themes, their thumbnails, capsules, spirits, memory objects, effects, or audio.
- `Assets/Worlds/Sakura/Objects/time_capsule_sheet.png` is present but unused at runtime; the renderer intentionally uses the separate sealed/open files.
- Several assets are intentionally reused: Sakura petal/firefly sheets are both environmental effects and Happiness/Love/Peace memory visuals; the shared jar-glass front and Memory Rain glow are common assets.
- Audio headers are valid for the supplied WAV files. WPF `MediaPlayer` compatibility was previously verified for the four MP3 tracks, but audible loop quality and desktop playback remain unverified.

## PNG inventory

Notation: `path — dimensions, pixel format/alpha, bytes`. “RGBA” means a decoded alpha channel exists; “opaque” means no alpha channel.

### Characters

- `Assets/Characters/cat_sheet.png` — 1536×192, RGBA, 75,252 B.
- `Assets/Characters/cat_spirit_actions_sheet.png` — 1536×192, RGBA, 84,864 B.
- `Assets/Characters/fox_sheet.png` — 1536×192, RGBA, 99,890 B.
- `Assets/Characters/fox_spirit_actions_sheet.png` — 1536×192, RGBA, 111,533 B.
- `Assets/Characters/rabbit_sheet.png` — 1536×192, RGBA, 23,942 B.
- `Assets/Characters/rabbit_spirit_actions_sheet.png` — 1536×192, RGBA, 64,299 B.
- `Assets/Characters/turtle_sheet.png` — 1536×192, RGBA, 121,175 B.
- `Assets/Characters/turtle_spirit_actions_sheet.png` — 1536×192, RGBA, 120,189 B.

All character sheets are eight horizontal 192×192 frames. The registry uses 6 FPS and feet anchor `(0.50,0.88)` for every theme. Static inspection found no whole-file duplicate; live frame continuity is still a manual QA item.

### Common effects and jar glass

- `Assets/Effects/fireflies_sheet.png` — 384×64, RGBA, 20,359 B.
- `Assets/Effects/memory_rain_glow.png` — 256×256, RGBA, 101,485 B.
- `Assets/Effects/petals_sheet.png` — 1024×128, RGBA, 20,198 B.
- `Assets/Jar/jar_glass_front.png` — 1600×900, RGBA, 215,979 B.

### Galaxy effects

- `Assets/Effects/Galaxy/shooting_stars_sheet.png` — 1536×128, RGBA, 45,416 B.
- `Assets/Effects/Galaxy/stars_sheet.png` — 1024×128, RGBA, 39,889 B.

### Ocean effects

- `Assets/Effects/Ocean/bubbles_sheet.png` — 768×96, RGBA, 14,244 B.
- `Assets/Effects/Ocean/fish_sheet.png` — 1536×128, RGBA, 29,907 B.
- `Assets/Effects/Ocean/jellyfish_sheet.png` — 768×128, RGBA, 32,295 B.

### Forest effects

- `Assets/Effects/Forest/butterflies_sheet.png` — 768×96, RGBA, 29,692 B.
- `Assets/Effects/Forest/fireflies_sheet.png` — 384×64, RGBA, 13,936 B.
- `Assets/Effects/Forest/leaves_sheet.png` — 1024×128, RGBA, 27,853 B.

### Sakura memory objects

- `Assets/Memories/Sakura/crystal_droplet.png` — 96×96, RGBA, 8,740 B.
- `Assets/Memories/Sakura/golden_star.png` — 96×96, RGBA, 15,037 B.
- `Assets/Memories/Sakura/seedling.png` — 128×128, RGBA, 16,789 B.
- `Assets/Memories/Sakura/small_stone.png` — 96×96, RGBA, 10,054 B.

### Galaxy memory objects

- `Assets/Memories/Galaxy/blue_crystal.png` — 96×96, RGBA, 14,856 B.
- `Assets/Memories/Galaxy/crescent_moon.png` — 96×96, RGBA, 14,261 B.
- `Assets/Memories/Galaxy/golden_star.png` — 96×96, RGBA, 12,689 B.
- `Assets/Memories/Galaxy/luminous_star.png` — 96×96, RGBA, 11,752 B.
- `Assets/Memories/Galaxy/meteorite.png` — 96×96, RGBA, 12,466 B.
- `Assets/Memories/Galaxy/miniature_planet.png` — 128×128, RGBA, 19,728 B.
- `Assets/Memories/Galaxy/pink_nebula_crystal.png` — 128×128, RGBA, 20,615 B.

### Ocean memory objects

- `Assets/Memories/Ocean/blue_seashell.png` — 96×96, RGBA, 7,180 B.
- `Assets/Memories/Ocean/coral_seedling.png` — 128×128, RGBA, 11,873 B.
- `Assets/Memories/Ocean/glowing_jellyfish.png` — 96×96, RGBA, 7,568 B.
- `Assets/Memories/Ocean/golden_coral.png` — 128×128, RGBA, 14,017 B.
- `Assets/Memories/Ocean/golden_pearl.png` — 96×96, RGBA, 6,357 B.
- `Assets/Memories/Ocean/pink_pearl.png` — 96×96, RGBA, 6,764 B.
- `Assets/Memories/Ocean/sea_stone.png` — 96×96, RGBA, 7,208 B.

### Forest memory objects

- `Assets/Memories/Forest/acorn.png` — 96×96, RGBA, 9,426 B.
- `Assets/Memories/Forest/dewdrop.png` — 96×96, RGBA, 9,498 B.
- `Assets/Memories/Forest/glowing_butterfly.png` — 96×96, RGBA, 12,799 B.
- `Assets/Memories/Forest/golden_mushroom.png` — 96×96, RGBA, 11,938 B.
- `Assets/Memories/Forest/oak_seedling.png` — 128×128, RGBA, 17,148 B.
- `Assets/Memories/Forest/sunflower.png` — 128×128, RGBA, 21,757 B.
- `Assets/Memories/Forest/wild_rose.png` — 96×96, RGBA, 12,085 B.

### World, room, thumbnails and capsule PNGs

- Sakura: `Worlds/Sakura/Jar/jar_thumbnail.png` — 320×360 RGBA, 126,797 B; `Objects/time_capsule_open.png` — 128×160 RGBA, 23,717 B; `Objects/time_capsule_sealed.png` — 128×160 RGBA, 23,490 B; `Objects/time_capsule_sheet.png` — 256×160 RGBA, 47,003 B; `Room/lantern_glow_sheet.png` — 1024×256 RGBA, 300,766 B; `Room/room_back_wall.png` — 1600×900 opaque, 310,281 B; `Room/room_lamp_glow.png` — 1600×900 RGBA, 257,508 B; `Room/room_shelves.png` — 1600×900 RGBA, 186,722 B; `World/afternoon_overlay.png` — 1600×900 RGBA, 230,183 B; `World/evening_overlay.png` — 1600×900 RGBA, 279,260 B; `World/glass_reflections.png` — 1600×900 RGBA, 109,275 B; `World/morning_overlay.png` — 1600×900 RGBA, 159,974 B; `World/night_overlay.png` — 1600×900 RGBA, 291,203 B; `World/pond_ripples_sheet.png` — 3200×900 RGBA, 210,986 B; `World/pond_water.png` — 1600×900 RGBA, 141,288 B; `World/sakura_tree.png` — 1600×900 RGBA, 223,574 B; `World/world_back.png` — 1600×900 opaque, 304,476 B; `World/world_ground.png` — 1600×900 RGBA, 155,883 B.
- Galaxy: `Worlds/Galaxy/Jar/jar_thumbnail.png` — 320×360 RGBA, 46,004 B; `Objects/time_capsule_open.png` — 128×160 RGBA, 30,407 B; `Objects/time_capsule_sealed.png` — 128×160 RGBA, 28,782 B; `World/crystals.png` — 1600×900 RGBA, 87,454 B; `World/glass_reflections.png` — 1600×900 RGBA, 118,751 B; `World/nebula.png` — 1600×900 RGBA, 155,378 B; `World/world_back.png` — 1600×900 opaque, 128,026 B; `World/world_islands.png` — 1600×900 RGBA, 115,383 B.
- Ocean: `Worlds/Ocean/Jar/jar_thumbnail.png` — 320×360 RGBA, 55,045 B; `Objects/time_capsule_open.png` — 128×160 RGBA, 32,328 B; `Objects/time_capsule_sealed.png` — 128×160 RGBA, 30,190 B; `World/coral_reef.png` — 1600×900 RGBA, 111,973 B; `World/foreground_decorations.png` — 1600×900 RGBA, 91,108 B; `World/glass_reflections.png` — 1600×900 RGBA, 86,639 B; `World/seabed.png` — 1600×900 RGBA, 97,287 B; `World/underwater_light_rays.png` — 1600×900 RGBA, 96,715 B; `World/world_back.png` — 1600×900 opaque, 96,807 B.
- Forest: `Worlds/Forest/Jar/jar_thumbnail.png` — 320×360 RGBA, 53,674 B; `Objects/time_capsule_open.png` — 128×160 RGBA, 25,233 B; `Objects/time_capsule_sealed.png` — 128×160 RGBA, 25,482 B; `World/ancient_trees.png` — 1600×900 RGBA, 111,594 B; `World/foreground_vegetation.png` — 1600×900 RGBA, 107,009 B; `World/glass_reflections.png` — 1600×900 RGBA, 72,027 B; `World/ground.png` — 1600×900 RGBA, 103,684 B; `World/sunlight_overlay.png` — 1600×900 RGBA, 80,880 B; `World/waterfall_stream.png` — 1600×900 RGBA, 124,745 B; `World/world_back.png` — 1600×900 opaque, 97,579 B.

## Audio inventory

All 18 files exist. WAV headers are PCM, mono, 44,100 Hz, 16-bit: four ambience files are 3,528,044 B (40 seconds), four Spirit sounds are 57,374 B (0.65 seconds), and six interaction effects are 88,244 B (1 second). The four MP3 files are each 3,073,296 B and start with an ID3 header; their WPF `MediaPlayer` opening/duration check passed previously at 128.05 seconds. Exact paths: `Audio/{Sakura,Galaxy,Ocean,Forest}/background.mp3`, `ambience.wav`, and species-specific `spirit_{rabbit,cat,turtle,fox}.wav`; `Audio/Interactions/{capsule_open,jar_open,jar_transition,memory_create,memory_rain,spirit_interaction}.wav`.

## Runtime usage and mismatch notes

- `AssetLoader` resolves pack URIs, uses `BitmapCacheOption.OnLoad`, preserves pixel format, freezes images, and caches successful and failed loads per loader instance. Sprite crops are separately cached by `(path, frame)` in the world control.
- The 1600×900 world and room coordinate spaces are preserved through a uniform `Viewbox`/`WorldRect`; `BitmapScalingMode.NearestNeighbor`, layout rounding and device-pixel snapping are enabled.
- The source contract describes Sakura pond water as a distinct layer; implementation stores it in the shared `Foreground` slot and draws it before the ripple frame, which is visually equivalent for Sakura but semantically fragile for future layer replacement.
- `WorldThemeRegistry` defines only normalized points and rectangular Forest exclusions, not authored polygons. Existing persisted valid positions are preserved; invalid ones migrate through repository loading.
- Ambient overlays are non-interactive in the custom world control. The room lantern overlay explicitly disables hit testing. Desktop hit testing and DPI visual alignment remain unverified.
- `time_capsule_sheet.png` is a valid optional composite but is not loaded; this is intentional, not a missing-asset defect.

### Phase 8.1.1a Sakura period assets

- `Assets/Worlds/Sakura/World/world_back_morning.png` — 1600×900, opaque RGB, 347,195 B.
- `Assets/Worlds/Sakura/World/world_back_afternoon.png` — 1600×900, opaque RGB, 346,677 B.
- `Assets/Worlds/Sakura/World/world_back_evening.png` — 1600×900, opaque RGB, 347,944 B.
- `Assets/Worlds/Sakura/World/world_back_night.png` — 1600×900, opaque RGB, 316,373 B.
- For each of `Morning`, `Afternoon`, `Evening`, and `Night`: `World/Periods/{Period}/ground.png`, `midground.png`, and `pond_water.png` — each 1600×900, `Format32bppArgb`, transparent with partial alpha. Sizes are respectively Morning 153,273/210,653/139,540 B; Afternoon 152,638/208,612/135,053 B; Evening 152,034/209,805/139,475 B; Night 151,659/217,874/137,037 B.
- All 16 files exist at the exact resolver paths, use the shared 1600×900 coordinate space, and contain no unexpected opaque RGBA canvas layer. No period `water`, `foreground`, `atmosphere`, or `reflections` variants were supplied; those layers fall back to base assets.
