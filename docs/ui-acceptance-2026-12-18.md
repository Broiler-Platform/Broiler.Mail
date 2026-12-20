# Calm reader automated acceptance — 18 December 2026

UX-10.3 remains open for failed budgets, gaps in automated coverage, and manual sign-off.

## Build and environment

Windows 11 Enterprise build 26300, x64, system display scale 150%. The build was based on `ca9c9725d520e61779d1422cd21124eaac20c141` with working-tree changes, SDK 11.0.101 and .NET 10.0.16 NativeAOT. Native automation ran in Windows PowerShell with desktop UI Automation assemblies. All scenarios used synthetic data.

## Automated results

| Check | Result |
| --- | --- |
| Published Windows x64 NativeAOT | Package and smoke passed. Native dependency, renderer compatibility and SQLite-free audits passed. The package is unsigned. |
| UI Automation | 6/6 probes passed, covering disclosures, draft and account error descriptions, 50 named message rows, all four Settings tabs, and stable runtime IDs across refresh. Inbox and modeless composer event transcripts captured. |
| Native gallery | 12/12 inbox/reader runs and 12/12 separate form runs at 640×480 and 1100×720 in light and dark had no automated findings. Each of Aquatic, Desert, Dusk and Night sky passed 4/4 runs at 200% simulated text size. |
| Native refresh and inline reply | One run passed all four variants. Final rerun cleared 3/4. The retained-message variant preserved the reader and passed the first inline-reply round trip, but the second opening missed draft focus and the window timed out on close. A separate UIA Invoke attempt also timed out. The source of the intermittent failure remains open. See `refresh-reconciled/summary.md` and `refresh-acceptance/summary.md`. |
| Portable Mail | 2,240/2,240 passed after updating locators for the batch summary and Settings tabs, copy assertions, and the asynchronous password retry focus check. |
| Linux managed host | 23/23 Release adapter tests passed. |
| Windows Mail | 360/360 passed after reconciling the reader assertion with the current 200% layout. All 32 focused reader and measurement cases also passed. |
| Android | Release build passed. Device acceptance remains open. |
| Browser fixture | UX-10.1 recorded the full Chromium smoke, including workspace views, search, attachments-related compose controls and reply. The native gallery and UIA probes above cover a subset of the full UX-10.3 workflow matrix. |

Native UIA matrix coverage remains open for the three-pane rail, inline Find, Search, Attachment and Remote Image controls, and the Unified, Outbox and Originals views across the target themes and scales. The NativeAOT 3 MiB attachment-save scenario and fresh ARM64 publication remain open. Screen-reader speech remains a manual check.

## Strict performance budgets

`Measure-UI.ps1 -Detail -Strict -Repeat 3` completed all 27 runs. Five comparisons exceeded budget and all required samples were present. The six everyday workloads met both latency limits. Idle recorded zero frames and every workload recorded zero unpainted steps. The HTML measurements exercise the standalone benchmark host and its synchronous tile raster path.

| Workload | Budget | Median |
| --- | ---: | ---: |
| Long HTML frame build p95 | 8 ms | 185.38 ms |
| Long HTML input-to-frame p95 | 16.7 ms | 185.52 ms |
| HTML zoom frame build p95 | 8 ms | 320.40 ms |
| HTML zoom input-to-frame p95 | 16.7 ms | 320.63 ms |
| Splitter allocation per frame p50 | 256 KB | 300.02 KB |

Cached HTML tiles built at 0.05 ms p95. The large cost appears when rendering new tiles, and zoom also relays out the document. The typing workload now routes input to the modeless composer and times its own frames.

Raw reports, UIA transcripts, screenshots and measurements are under `artifacts/ux-10.3/` in the verification workspace. See `uia-reconciled/summary.md`, `transcript-reconciled/transcript.txt`, `gallery-baseline/summary.md`, `gallery-forms/summary.md`, and `performance-acceptance/summary.md` and `summary.json`. The two full suites wrote `ux-10.3-windows-final.trx` and `ux-10.3-portable-final.trx` under `artifacts/windows-tests/`. The Windows x64 package archive SHA-256 is `901A580EF88E8653FFA02165480FE47865E71826E1ED46F6ACEFAFFC82F08B8B`.

## UX-10.3 follow-up

The Windows x64 NativeAOT package smoke and release audits passed on the updated build. The unsigned archive SHA-256 is `792AD13F12281D9F873DCEAD4C0039053B616D4613A92791E63D150AB19B6EBF`. The focused portable suite passed 173/173, including a new regression test for repeatedly reopening the same inline draft.

Native refresh still cleared 3/4 variants in `refresh-space/summary.md`. The retained-message case preserved the original and passed the first UI Automation close and focus return. Its second opening left focus on Reply and the process missed the five-second close deadline. The change restores focus before detaching the composer and defers the Close reply button action until after its invocation. This failure remains open on the native path.

The thresholds and workloads stayed the same. HTML reflow and missing-tile raster now run in the background. The viewport-ready sample waits for the requested layout and all visible tiles so that prompt frame feedback and content completion are both reported.

| Comparison | Budget | Follow-up median |
| --- | ---: | ---: |
| Long HTML frame build p95 | 8 ms | 0.05 ms |
| Long HTML input-to-frame p95 | 16.7 ms | 0.23 ms |
| HTML zoom frame build p95 | 8 ms | 1.14 ms |
| HTML zoom input-to-frame p95 | 16.7 ms | 16.06 ms |
| Splitter allocation per frame p50 | 256 KB | 297.90 KB |

Viewport-ready p95 was 108.54 ms for long HTML and 650.84 ms for zoom. Interactive responsiveness improved while the full zoomed viewport still took longer to complete. The full strict run completed 24 of 27 trials. The first modeless typing run timed out waiting for the window thread and did not produce a sample, so the strict run failed. See `performance-final/summary-evaluated.md` for the eight completed workloads and `performance-final/type-system-1.err.txt` for the timeout. The focused Windows HTML and measurement suite passed 90/90.

## NativeAOT follow-up — 20 December 2026

Windows x64 NativeAOT package smoke and release audits passed with synthetic data. Validation archive `0.1.0-preview.5` SHA-256 is `E80DE8B388170DEC14D7C6A881D14B0DCB3026043FC1D926132C485C4E32CD31`.

A debugger stack showed the Windows UI thread waiting on parallel caption raster. Startup now configures single-threaded software raster before the first caption is measured. The native refresh results show four clean variants and ten inline reply reopen/close round trips, alternating UI Automation Close reply and Escape, with focus restored and successful process exit. The focused portable suite passed 171/171.

All 27 strict trials completed with zero budget misses, zero missing data and zero unpainted steps. Modeless typing completed 600 steps in each trial at 4.08 ms input-to-frame p95 (median). Stable reader wrap widths brought splitter allocation to 252.85 KB/frame in each trial (limit 256 KB). Preview zoom input-to-frame p95 passed at 1.92 ms by the three-run median, with one trial at 20.65 ms. Full zoomed content took 678.02 ms at viewport-ready p95, which is tracked separately.

Evidence is under `artifacts/ux-10.3/performance-close-release/summary.md` and `artifacts/ux-10.3/refresh-close-release/results.json`. The outstanding coverage and manual sign-off from the earlier record remain open.

## Native coverage follow-up — 20 December 2026

- **Windows x64 NativeAOT package and UI Automation:** package smoke passed. The workspace probe passed all eight configurations at 1100×720 DIPs: Light and Dark at 100% and 200% simulated text, plus Aquatic, Desert, Dusk and Night sky at 200%. Each ran 11 assertions for the Mail folders tree, message list, loaded-message search and Ctrl+K focus, Find, the attachment and blocked-image controls, the separate modeless composer HWND, and the Unified, Outbox and Saved Originals lists. The memory-only demo exercises loaded-message search and empty workspace lists. Saved-mail indexing and populated workspace interaction are outside this native UIA matrix. The probe observes the blocked-image action without fetching an image. Evidence: `artifacts/ux-10.3/uia-workspace-final/matrix.json` and per-case reports. Reproduce with `scripts/Accept-UiaMatrix.ps1 -Executable <published-exe> -Output <directory>` in Windows PowerShell.
- **3 MiB reader Save as:** passed the dedicated x64 NativeAOT protocol probe. A single button click saved the exact 3 MiB payload under its RFC 2231 name, `Bericht – März.pdf`. The real attachment reader issued one additional read-only source fetch over pinned loopback TLS and the picker supplied a temporary destination. Evidence: `artifacts/ux-10.3/attachment-save.txt`. The full protocol probe separately encountered a mutation-repair failure during an exploratory run. Run the isolated check with `Broiler.Mail.ProtocolProbe.exe --attachment-save`.
- **Windows ARM64 NativeAOT:** open. The AMD64 workstation restored ARM64 assets and compiled the managed projects. Native linking failed because the installed Visual Studio toolchain has no ARM64 linker. No matching ARM64 runner was available for same-revision execution. The existing `windows-11-arm` job publishes and smoke-tests the matching executable and now picks up the attachment subprobe through `Confirm-M0Probes.ps1`. No ARM64 result is claimed for this revision.

## Populated native workspace follow-up — 20 December 2026

Windows x64 NativeAOT package smoke passed for validation build `0.1.0-preview.7` (archive SHA-256 `5954BB3FA3F0F9839DA9F95E3B30861BA41462F14F4B1413277FCF428E7C5F05`). The `saved-workspace` scenario seeds a temporary Broiler.Data cache and originals catalog plus a retained draft in memory. It uses synthetic accounts and messages.

The native UI Automation probe passed **104 assertions across all eight configurations** at 1100×720 DIPs: Light and Dark at 100% and 200% simulated text, plus Aquatic, Desert, Dusk, and Night sky at 200%.

| Workflow | Verified behavior |
| --- | --- |
| Indexed saved-mail search | Submitted a phrase present only in retained message text. Search Details reported the indexed word phrase engine. Exactly the expected message appeared. |
| Unified Inbox | Selected the populated row through UI Automation and read its saved body preview and message UID. |
| Outbox | Selected the retained submission and read its subject and SMTP details through UI Automation. |
| Saved Originals | Selected and verified the stored original. The details exposed the expected UID and SHA-256 field. |

Evidence: `artifacts/ux-10.3/populated-workspace-matrix/matrix.json` and per-case reports. Reproduce in Windows PowerShell with `scripts/Accept-UiaMatrix.ps1 -Check saved-workspace -Executable <published-exe> -Output <directory>`. The ARM64 and manual acceptance status is unchanged.

## Manual checks still open

- **H01-1–25** — Narrator and NVDA speech for the workspace, reader, composer, setup, settings and attachment workflow.
- **IME-1–8 and KEY-1–6** — physical Japanese/Chinese composition and German AltGr/dead keys, including shortcut isolation.
- **PTR-1–5, DPI-1–6, HC-1–5, TXT-1–2 and MOT-1** — touchpad and tilt wheel, real multi-monitor DPI, OS contrast/text size, and reduced motion.
- **ARM-1–3, LIN-1 and AND-1** — interactive Windows ARM64, Linux X11/Secret Service and Office launch, and Android device acceptance.
- **SMTP-1–5** — dedicated-provider sign-in checks for this revision, if included in the acceptance scope.

Steps and evidence requirements are in the [manual checklist](ui-manual-acceptance-checklist.md).
