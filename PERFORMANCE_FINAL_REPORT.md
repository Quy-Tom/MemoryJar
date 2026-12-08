# Performance Final Report — Phase 8.3.6

Audit date: 2026-12-08 (Asia/Saigon)

## Method and authority

The raw JSON files are authoritative. The final summary references the existing
Release, no-debugger, isolated-root runs with fixed Afternoon time and muted
audio. Most primary runs used 5 seconds warm-up and 30 seconds steady-state.
The exact raw files are preserved; summary values are not new measurements.

## Representative results

Coverage is partial rather than a claim of full completion: all four themes have
preserved 30 FPS raw runs, while the preserved 15/60 FPS runs are Galaxy-only.
The requested 15/30/60 matrix for every theme was not re-run in this bounded
session.

At 30 FPS with 10 memories per jar, the existing after suite measured Sakura
3.34% CPU / 342.5 MiB working set / 29.16 renders per second, Galaxy 3.01% /
322.8 MiB / 29.26, Ocean 4.10% / 334.2 MiB / 29.25, and Forest 3.04% /
345.7 MiB / 29.18.

Galaxy 15 and 60 FPS measured 4.96% / 14.64 renders per second and 5.74% /
54.60 renders per second in the final rendering-after run. The three-repeat
historical suite is in `PERFORMANCE_REGRESSION_REPEATS.json`; its Galaxy 15
median was 2.00% CPU and 14.60 renders per second. The differing 15 FPS value
is retained as an observed run-to-run variance, not discarded.

Large Sakura collections remain the limiting case: 500 memories measured
9.73% CPU, 354.2 MiB working set and 29.21 renders per second; 1,000 measured
12.19%, 363.7 MiB and 16.01 renders per second.

## Cache and storage observations

The source reports show bounded 16-jar repository caches, asset cache residency
of roughly 37–50 MiB decoded for the active theme, and JSON reads/writes
decreasing or remaining stable after the Phase 8.3.5 changes. Photo-cache
behavior with real attachments was not measured.

## Stress and interaction verification

The requested 5/10/5 minute stability runs, minimize/restore sequence,
navigation automation, editor/photo stress, and audio-enabled run are
**NOT VERIFIED**. Desktop interaction is likewise not claimed. See
`PERFORMANCE_STRESS_TEST.json` and `DATA_INTEGRITY_TEST_REPORT.md`.

## Production-path cleanup

The retained DrawingGroup prototype was rejected by the prior benchmark and is
no longer exposed through runtime options or production code. Historical raw
prototype data and reports remain for auditability.

## Remaining risks

- 1,000-memory rendering is still visibly and computationally expensive.
- WPF working set is materially above decoded asset estimates; managed/native
  attribution was not measured.
- GPU, managed heap, photo cache and audio metrics are Not Measured.
- Manual QA and dedicated service-level integrity tests remain required.
