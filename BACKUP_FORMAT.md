# Memory Jar backup format

Phase 7.2 backups use ZIP archives with the `.memorybackup` extension. Archives contain only persistent data: `settings.json`, `jars/**` metadata, JSON collections and referenced media attachments. Artwork, audio, application binaries, caches, temporary files, recovery `.bak` files and previous backup archives are excluded.

Each archive contains `manifest.json` with format version, application version, schema version, creation time, backup type, jar/memory counts, file sizes and SHA-256 checksums. Restore rejects unsupported schema versions, duplicate entries, traversal/rooted paths, unsafe `backups/**` entries, excessive entry counts or expanded size, checksum mismatches, malformed models and missing attachment references.

Restore validates and extracts into an isolated staging directory, creates an external safety archive, then replaces the live data directory with rollback support. The process is local-only and asynchronous. Archives contain personal journal content and attachments; they are not encrypted.
