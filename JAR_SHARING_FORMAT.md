# `.memoryjar` sharing format

Phase 7.3 uses an offline ZIP package. It contains only the selected jar metadata, selected memories, optional opened capsules, optional local photos, optional Spirit data, `world.json`, and a `manifest.json` with file sizes and SHA-256 checksums.

The package never includes global settings, other jars, sealed capsules, application artwork/audio, caches, or Memory Rain history. Import validates schema/theme, duplicate entries, safe relative paths, attachment extensions, checksums, entry count, and expanded size before staging. Imported jar, memory, capsule, Spirit, attachment, and opened-capsule conversion IDs are remapped to new IDs. Existing jars are not modified.

Gift exports add sender, recipient, personal message, and timestamp metadata. A gift is still ordinary portable JSON data: it is not encrypted, access-controlled, or tamper-resistant. Users should use a trusted transport if privacy matters.
