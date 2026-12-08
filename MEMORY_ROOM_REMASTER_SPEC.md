# Memory Room Remaster Specification

Phase 8.1.5 contract for future authored Memory Room artwork. Existing PNGs remain in use and must not be replaced until the authored remaster is supplied.

## Shared canvas and assets

All room artwork uses one opaque/transparent 1600×900 canvas and the same origin as the current `Viewbox`.

| Layer | Path | Canvas | Alpha | Order |
|---|---|---:|---|---:|
| Wall/background | `Assets/Worlds/Sakura/Room/room_back_wall.png` | 1600×900 | Opaque | 1 |
| Lamp bloom | `Assets/Worlds/Sakura/Room/room_lamp_glow.png` | 1600×900 | RGBA | 2 |
| Shelves/props | `Assets/Worlds/Sakura/Room/room_shelves.png` | 1600×900 | RGBA | 3 |
| Lantern animation | `Assets/Worlds/Sakura/Room/lantern_glow_sheet.png` | 1024×256, 4×256×256 | RGBA | 4, mouse-transparent |
| Interactive jars | theme `Jar/jar_thumbnail.png` | Sakura/Galaxy/Ocean/Forest 320×360 RGBA | RGBA | 5 |
| Jar glass/reflection | shared/theme glass assets | 1600×900 where applicable | RGBA | authored layer contract |

The room must preserve the authored pixel-art composition at 100%, 125% and 150% DPI. Use uniform scaling only; use nearest-neighbor for pixel-art layers and do not sharpen or resample source artwork artificially.

## Shelf slot contract

Slot coordinates are normalized to the 1600×900 canvas. `BaselineY` is the visible bottom anchor of the jar thumbnail, not the top-left of its WPF button. The current runtime derives the button top as `BaselineY - 168/900`.

| Page | Slot | Center X | Baseline Y | Intended surface |
|---:|---:|---:|---:|---|
| 0 | 0 | 0.255 | 0.6111 | left work-shelf surface |
| 0 | 1 | 0.400 | 0.6111 | left work-shelf surface |
| 0 | 2 | 0.600 | 0.7056 | lower center/right shelf surface |
| 0 | 3 | 0.755 | 0.7056 | lower right shelf surface |

Future artwork must keep these surfaces clear and visually distinct. Additional pages reuse these four normalized slots; automatic assignment remains deterministic and free-position dragging remains deferred.

## Jar thumbnail contract

- Source: `Assets/Worlds/{Theme}/Jar/jar_thumbnail.png`.
- Native canvas: 320×360 RGBA, no baked UI text or labels.
- Runtime display box: approximately 150×168 logical artwork pixels.
- Visible bottom anchor: the lowest non-transparent jar pixel must rest exactly on `BaselineY`.
- Transparent padding must be measured during authoring; it must not change the normalized slot baseline.
- Display each jar name once, below or integrated with the interactive jar presentation; theme identity belongs in tooltip/metadata, not a duplicate visible subtitle.
- Interactive container remains transparent and mouse-enabled; decorative room layers remain mouse-transparent.

## Reserved and excluded areas

Future room artwork must reserve the four slot surfaces above for interactive jars. Decorative jars, bottles, books, plants, lanterns and dense foliage must not occupy the slot bounds or create ambiguous click targets. Do not bake fake interactive jars, text, buttons or navigation into PNGs.

Recommended exclusion rectangles in normalized space for authored decorative objects should be documented with the delivered artwork. The supplied lantern glow is centered near `(838,265)` in room coordinates and must not intercept input.

## Responsive rules

- Fit the 1600×900 artwork uniformly inside the available scene region.
- Fill excess aspect-ratio space with the surrounding deep-plum room color; never stretch the artwork.
- Keep the title bar in a responsive Grid: branding/title star column, controls Auto column.
- Keep room header, scene, footer navigation and room actions as visually separate regions.
- At 1024×768, 1280×720, 1366×768 and 1920×1080, no title, jar label, action or navigation control may clip or overlap.
- Window chrome controls must remain at the far right and retain `WindowChrome.IsHitTestVisibleInChrome=True`.

## Artwork quality requirements

The remaster should provide a warm wooden room with clear empty shelf space, layered lighting, detailed props outside interactive slots and consistent pixel-art resolution. Existing low-resolution artwork must not be artificially upscaled or filtered and remains the fallback until approved replacement artwork is supplied.

## Phase 8.1.5 supplied-artwork integration notes

`Assets/ROOM_INTEGRATION_NOTES.txt` confirms that shelf props are baked into
`room_back_wall.png`; `room_shelves.png` is intentionally transparent and is
retained only as the authored layer slot. The four runtime slots use corrected
baselines of 550px on the left and 635px on the right, with centers chosen to
avoid the flower pot near x=760 and the right shelf edge.

The runtime centers the 170px transparent hit area on each slot, crops
transparent thumbnail padding before display, uses a 150x168 uniform display
box, nearest-neighbor scaling, and shows only the jar name. Theme identity
remains available through the tooltip rather than a duplicate visible subtitle.
These coordinates are normalized artwork coordinates and do not alter persisted
jar page/slot values. The supplied lantern is centered near (838,265), using a
256px frame positioned at (710,137), and remains mouse-transparent.
