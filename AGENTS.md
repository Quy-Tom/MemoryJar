# Memory Jar – Little Worlds, Real Memories

## Product vision

Memory Jar is a beautiful offline Windows application combining a personal journal, collectible miniature worlds, and cozy game mechanics.

Users preserve real-life memories inside magical glass jars. Each memory becomes a unique visual object. Over time, these memories form a living miniature world.

The application should feel like a polished cozy indie game rather than a traditional diary or CRUD application.

## Development environment

- Windows 10/11.
- Visual Studio Code.
- Codex coding agent.
- C# and .NET 10.
- WPF.
- PowerShell and .NET CLI.
- Intel Core i5-1135G7 with integrated graphics.
- No Visual Studio IDE required.

## Technical constraints

- Completely offline.
- No backend.
- No account registration.
- No paid APIs.
- No SQLite or database engine.
- Use System.Text.Json for persistence.
- Minimize external dependencies.
- Store user data under %LocalAppData%/MemoryJar/.
- Store images and audio as separate files.
- Use atomic file replacement and backup recovery.
- Support schema versioning.
- Load detailed jar data only when needed.
- Never store user data inside the build directory.

## Art direction – highest priority

Create a visually beautiful, emotionally engaging application.

Art style:

- High-quality cozy pixel art.
- Magical glass terrariums.
- Fantasy miniature dioramas.
- Soft pastel colors.
- Warm atmospheric lighting.
- Detailed textures and shading.
- Beautiful glass reflections.
- Multiple visual depth layers.
- Cute animated creatures.
- Gentle, natural movement.

The artwork must not look like a basic programming demonstration.

Do not use simplistic rectangles, circles, or emojis as final artwork.

Use original PNG sprites, sprite sheets, layered backgrounds, and reusable animation assets where appropriate.

If external assets are used, verify their licenses and document their sources.

Prioritize visual quality over aggressive RAM optimization.

## Core features

### Memory Room

A cozy room containing shelves of magical glass jars.

Users can create, name, open, organize, customize, and delete jars.

The main interface should feel like a game environment rather than an enterprise dashboard.

### Jar themes

- Sakura Jar: cherry blossom garden, pond, petals, rabbits.
- Galaxy Jar: planets, stars, nebulae, shooting stars.
- Ocean Jar: fish, coral, bubbles, underwater lighting.
- Forest Jar: trees, mushrooms, streams, forest creatures.
- Winter Jar: snowy village, snowfall, warm cottage.
- Sky Jar: floating islands, waterfalls, clouds.

Complete Sakura Jar to a high visual standard before implementing the other themes.

### Memories

Each memory supports:

- Unique ID.
- Title.
- Content.
- Event date.
- Creation date.
- Emotion.
- Tags.
- Favorite status.
- Optional image and audio attachments.
- Visual object type.
- Associated jar.

Users can create, edit, delete, search, and revisit memories.

Saving a memory should trigger a magical animation that transforms it into an object inside the jar.

Clicking an object reveals its associated memory.

### World progression

The miniature world grows as memories accumulate.

Unlock plants, flowers, animals, decorations, and environmental details.

Support offline progression using elapsed time.

Do not punish users for inactivity.

Do not introduce mandatory daily tasks or streaks.

### Memory Spirit

A cute creature living inside the jar.

It can walk, sleep, explore, play, and interact with its surroundings.

It does not require constant care.

### Time Capsule

Users can write letters or memories to their future selves and choose an opening date.

Display sealed capsules with countdowns and opening animations.

Clearly distinguish UI-based locking from actual encryption.

### Memory Rain

Occasionally present an old memory as a glowing object or falling star.

Allow users to revisit random memories and memories from the same date in previous years.

Allow disabling this feature and excluding individual memories.

### Connected Jars

Export and import jars as portable .memoryjar files.

Include associated memories and optional media.

Validate imported data and archive paths.

No server required.

## Rendering and animation

- Use a reusable 2D rendering architecture.
- Support layered sprites and sprite sheet animations.
- Use one centralized animation loop where practical.
- Use elapsed time or delta time.
- Cache brushes, images, textures, and reusable drawing resources.
- Avoid unnecessary per-frame allocations.
- Support configurable 15, 30, and 60 FPS.
- Pause or reduce rendering when minimized.
- Dispose resources correctly.

Visual effects include falling petals, fireflies, water ripples, moving clouds, magical particles, soft glow, weather, and day/night transitions.

## Data storage

Suggested structure:

%LocalAppData%/MemoryJar/
- settings.json
- jars/
  - jar-id/
    - jar.json
    - memories.json
    - world.json
    - media/
- capsules/
- backups/

Use JSON serialization with System.Text.Json.

Keep persistence behind independent services.

Implement safe writes, recovery, backups, and validation.

Do not claim that plain JSON is encrypted.

## Project architecture

Organize code into appropriate directories:

- Models
- Views
- ViewModels
- Controls
- Services
- Data
- Rendering
- Animation
- Worlds
- Entities
- Assets
- Themes
- Utilities

Use MVVM where appropriate without overengineering.

Separate rendering, persistence, business logic, and UI.

## User experience

- Beautiful onboarding.
- Vietnamese and English support.
- Smooth transitions.
- Minimal visual clutter.
- Meaningful empty states.
- Optional relaxing audio.
- Clear error messages.
- Confirmation before deleting important data.
- Demo data separated from real user memories.
- No telemetry by default.

## Development rules

- Directly create and modify project files.
- Do not only provide code examples.
- Build after each major implementation.
- Fix compilation errors before continuing.
- Test implemented functionality where possible.
- Never claim untested features are working.
- Do not implement unrelated features.
- Avoid unnecessary dependencies.
- Maintain IMPLEMENTATION_STATUS.md.
- Record completed features, pending work, technical decisions, and known issues.
- Maintain README.md with build and run instructions.
- Configure VS Code debugging and build tasks.

Prioritize quality over feature count.