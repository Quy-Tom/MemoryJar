# Performance Optimization Report — Phase 8.3.5

Audit date: 2026-12-08 (Asia/Saigon)

## Implemented changes

- Added bounded per-repository LRU caches for loaded memory and capsule
  collections. The limit is 16 jars per repository; cache invalidation occurs
  on application reload, writes, deletes and import/restore reload paths.
- Avoided the duplicate `MemoryRepository.LoadAsync` in memory movement and
  retained the updated collection after atomic saves.
- Added a lightweight in-memory search index for the active Memories source.
  Title, content and joined tags are prepared once per memory object; search
  keeps the existing case-insensitive semantics, emotion filter and date
  ordering.
- Added opt-in JSON read/write counters to the profiling probe. Normal runs
  have no diagnostic file or counter work.
- Changed Connected Jar export to keep attachment paths and stream media into
  the ZIP instead of building a `byte[]` for every photo. Hashing remains
  incremental and archive validation/format/security rules are unchanged.
- Preserved atomic JSON replacement, backup recovery, schema validation,
  import rollback and photo relative-path behavior.

## Baseline and after measurements

`PERFORMANCE_STORAGE_BEFORE.json` was captured before these storage changes;
`PERFORMANCE_STORAGE_AFTER.json` uses the same Release fixture method, 5-second
warm-up, 10-second bounded steady-state sample, muted audio and isolated roots.

| Scenario | Startup before → after | WS median before → after | CPU avg before → after |
|---|---:|---:|---:|
| 3 jars / 10 memories | 3105 → 997 ms | 361.5 → 347.0 MiB | 7.74 → 3.82% |
| 10 jars / 10 memories | 971 → 990 ms | 348.7 → 348.7 MiB | 7.68 → 4.00% |
| 30 jars / 10 memories | 1478 → 965 ms | 348.8 → 348.4 MiB | 7.08 → 3.29% |
| 100 jars / 10 memories | 1563 → 1105 ms | 350.0 → 349.6 MiB | 5.11 → 3.11% |
| 10 memories/jar | 1767 → 1115 ms | 345.3 → 348.7 MiB | 4.32 → 2.74% |
| 100 memories/jar | 1218 → 993 ms | 352.5 → 356.9 MiB | 15.57 → 5.03% |
| 500 memories/jar | 1858 → 1083 ms | 362.4 → 364.0 MiB | 20.61 → 10.29% |
| 1,000 memories/jar | 1776 → 1012 ms | 369.8 → 365.7 MiB | 14.00 → 11.08% |

Startup/process measurements are subject to cold/warm OS and WPF variance;
they are reported as observed, not as guaranteed percentage improvements.

After-run JSON I/O counters showed one metadata/memory read per loaded jar in
the startup/open path and two JSON writes for fixture startup migration/state
updates. Representative after counts were 6/2 reads/writes for the 3-jar
fixture, 13/2 for 10 jars, 33/2 for 30 jars, and 103/2 for 100 jars. These
counters are process observations, not a complete CRUD transaction trace.

## Storage and cache policy

- Production data root remains `%LocalAppData%/MemoryJar` unless an isolated
  profiling root is explicitly supplied.
- Memory/capsule caches retain at most 16 jar collections each and are cleared
  on `AppServices.LoadAsync` reload. Cache entries are replaced after atomic
  saves/deletes.
- No data is deleted by cache eviction. Orphaned user attachments remain a
  documented cleanup concern and are not automatically removed.
- JSON remains the persistence format; no database or schema migration was
  introduced.
- World and photo caches remain separate from repository data caches.

## Backup and Connected Jar findings

Backup creation already streamed files and computed SHA-256 hashes from file
streams. It was left unchanged. Connected Jar export was changed to stream
attachment files during archive creation; manifest sizes and SHA-256 values are
still calculated and validated before the archive is committed.

## Data integrity status

Source/build verification confirms atomic writes, `.bak` recovery, schema
validation, path traversal checks, archive limits and import rollback remain in
place. The isolated benchmark processes completed without production-data
access and all profiling processes/temporary fixtures were removed.

Automated CRUD restart tests, concurrent repository operations, deliberate
corrupt-file recovery, backup restore, Connected Jar import/export with real
media, missing/corrupt attachment cases and cache invalidation after restore
were not exercised through a dedicated service harness in this environment.

## Rejected or deferred alternatives

- No database/search engine was introduced.
- No unbounded global memory cache was introduced.
- No background parallel file loading was added.
- No deferred critical writes or write-behind queue was added.
- Full service-level latency and allocation attribution requires a dedicated
  non-UI benchmark harness and remains future work.

## Remaining limitations

- Memories screen filtering still runs on the WPF UI thread; the index reduces
  repeated string preparation but does not provide virtualization.
- 1,000-memory worlds still show the rendering bottleneck documented in the
  rendering reports.
- Backup/export/import latency, peak archive memory and disk I/O need direct
  service-level measurements.
- Manual desktop verification and production-data restart testing remain
  intentionally unperformed.
