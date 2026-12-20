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

## Windows ARM64 CI attempt

Windows ARM64 NativeAOT acceptance remains open. The existing CI run for base commit `ca9c972` skipped the package job after its prerequisite Windows tests failed. The current Calm reader changes are in the local working tree and have no corresponding remote revision. Automatic approval review rejected pushing a validation snapshot because the action would upload modified and untracked workspace files to GitHub without specific authorization for that export. No matching ARM64 package, smoke result, or artifact was produced.

## Windows ARM64 CI result — 20 December 2026

[CI run 50604601293](https://github.com/Broiler-Platform/Broiler.Mail/actions/runs/50604601293) passed on `windows-11-arm` for `34f1d50aead4658d632cec8413bd178e9e3697a7`. The build manifest confirms a clean, self-contained `win-arm64` NativeAOT build, ARM64 process architecture, SDK 11.0.101, runtime 10.0.16, and a passing synthetic package smoke. The standalone 3 MiB reader Save as smoke also passed with the RFC 2231 filename, exact bytes and one read-only loopback TLS source fetch.

The unsigned validation archive SHA-256 matched the uploaded checksum: `D64C5E2FE93B011B8ADAD0F33C6717D9064827341D158002A42B637178CF8AB2`. This closes ARM-1. Interactive ARM64 demo and UI gallery checks ARM-2 and ARM-3 remain open.

## Windows ARM64 desktop acceptance — 20 December 2026

The initial desktop runs used the checksum-verified NativeAOT package from CI run 50604601293. The follow-up published and smoke-tested a fresh win-arm64 NativeAOT build. Both used synthetic data.

- ARM-2 automated evidence: all four native refresh variants and ten inline reply reopen/close round trips passed. UI Automation changed the inline HTML zoom. The native workloads completed 600 modeless typing steps and 20 live theme changes with zero unpainted steps. The foreground keyboard path could not open Settings on the hosted runner, and the workspace shortcut probe failed on all eight configurations after its initial UIA control checks passed. A follow-up on the hosted ARM64 desktop changed inline HTML zoom, opened the native Settings window, selected Dark using the theme control, invoked Save settings, and verified the saved status and the synthetic settings store. Physical foreground keyboard and pointer parity still need a Windows ARM64 desktop session. [Settings and zoom follow-up](https://github.com/Broiler-Platform/Broiler.Mail/actions/runs/50636341382) [Refresh and workspace evidence](https://github.com/Broiler-Platform/Broiler.Mail/actions/runs/50631501714) · [Zoom, typing and theme evidence](https://github.com/Broiler-Platform/Broiler.Mail/actions/runs/50631951497)
- ARM-3 gallery: automatic scenario discovery returned zero cases. The explicit gallery ran 24 cases across six fixtures at 640×480 and 1100×720 in Light and Dark on Windows 11 ARM64. It captured 24 screenshots. Twenty cases were clean. All four large-draft cases reported that Tab reached the offscreen To field and Hide Cc and Bcc button. The gallery gate remains open for those findings, full coverage, and visual review. [Gallery report and screenshots](https://github.com/Broiler-Platform/Broiler.Mail/actions/runs/50632030022)

- ARM-3 follow-up: the draft focus traversal now scrolls newly focused controls into view, and gallery discovery reads the Windows executable help output directly. The full ARM64 matrix ran 24 synthetic fixtures at 640×480, 1100×720 and 1920×1080 in Light and Dark. All 144 cases had zero automated findings and produced screenshots. The six large-draft cases completed a 12-stop Tab cycle including To, Hide Cc and Bcc, Cc, Bcc, Subject and Message, with no offscreen stops. Visual review covered all 144 screenshots, including the compact inbox and the separate composer, account and Settings windows. No blocking visual issue was observed. The second full run also passed all 144 cases, and all 144 screenshot files matched the reviewed set byte for byte. The gallery used one display at 100% scale with standard contrast and captured compact inbox fixtures before opening the reader. [Full gallery, screenshots, and Settings evidence](https://github.com/Broiler-Platform/Broiler.Mail/actions/runs/50636341382)

## Non-ARM64 manual acceptance follow-up — 20 December 2026

All app scenarios in this pass used synthetic data or a fresh empty profile. Windows checks used the current x64 Release build from `ca9c972` with working-tree changes, SDK 11.0.101, Windows 11 Enterprise build 26300, and one display at 150% scaling. The Windows Mail DLL SHA-256 was `A6CD8B2ABAD9D191A60D35714CE28542DE408BBA1354D1B7A298A36C811E9B1F`. The package versions match the ARM64 gallery's Broiler packages.

| Checklist | Result | Evidence and remaining work |
| --- | --- | --- |
| HC-1–5 | Partial | Reviewed native captures from all four simulated contrast palettes. Selection, controls, error notices and scrollbar thumbs were distinguishable in the captured states. The initial matrix had 29/32 clean captures, with three five-second close timeouts. All 16 targeted retries with a three-second settle passed. Real OS contrast switching, hover/focus interactions and restoration of the saved theme remain open. |
| TXT-1–2 | Fail in visual review | All 16 fixed-scale and 12 actual Windows user text-size startup geometry runs were clean. The actual 150% and 225% startup captures reproduced the layout issues, and the previous system preference was restored. At 150%, the Settings tab strip and some HTML header actions were partially clipped. At 225%, the compact HTML reader initially showed an attachment heading and largely blank body space, with the content below the initial viewport, and the compact inbox consumed most of its height in chrome. The Settings tab strip is visibly cut off. Live reflow, tab reachability and zoom/reset still need interactive verification. |
| MOT-1 | Partial pass | Read back actual Windows Animation effects off and on and restored the original On setting. Three settled screenshots per setting (inbox, composer and Settings) were pixel-identical. Motion while changing tabs, opening Cc/Bcc, selecting rows and switching themes remains open. |
| LIN-1 | Partial pass | Reran the prior instrumented UX-08.4 build on x64 WSL2 under Xvfb/Mesa. The X11/EGL window exited after WM_DELETE_WINDOW and the synthetic subject and body persisted on disk. The test distro lacks `secret-tool`. Reopen through Office, clipboard, picker, external links and a desktop session with Secret Service remain open. |
| AND-1 | Partial / blocked | API 36 x86-64 emulator, installed Debug 0.1.0-preview.1 from 17 December. An isolated Android user reached the fresh Account form in portrait. A subsequent user switch produced a System UI ANR and the landscape capture stayed on the loading surface. No drawer, rotation behavior, password dialog, SAF, offline reading, reply or touch-target pass is claimed from this run. Prior UX-08.2/08.3 emulator evidence remains recorded in the roadmap. |
| H01-1–25, IME-1–8, KEY-1–6, PTR-1–5, DPI-1–6 | Not run | Still need actual Narrator/NVDA speech review, Windows input-language and keyboard workflows, precision touchpad and tilt wheel, and mixed-DPI monitor testing. Existing UIA and injected input evidence do not certify these checks. |
| SMTP-1–5 | Out of scope for synthetic run | Dedicated-provider sign-in requires a live test account if it is in the release scope. |

Local capture directories: `ux-103-manual/contrast-*`, `recheck-*`, `text-150`, `text-225`, `os-text-150`, `os-text-225`, and `motion-*`. The same evidence directory contains `x11-close.log`, the X11 screenshot and Android screenshots.


## Windows large-text clipping follow-up — 20 December 2026

The Settings tab strip used shorter labels and tighter horizontal padding. At large text sizes, the reader placed attachment and remote-image notices in the scrollable header with the message controls. The message body retained its own viewport. Header boundaries accounted for the individual preview rows.

Windows 11 x64 build 26300, one display at 150% scaling, current Release build from `ca9c972` with working-tree changes and SDK 11.0.101. Used the actual Windows user text-size preference at application start and restored its previous default afterward. All mail data was synthetic.

| Windows text size | Window sizes | Result |
| --- | --- | --- |
| 150% | 640×480 and 1100×720 | All four Settings tab labels fit. Plain-text and HTML messages started within the visible reader. All 6 gallery cases passed. |
| 225% | 640×480 and 1100×720 | All four Settings tab labels fit. Both reader formats showed the start of the message. At 640×480 the rest of the two-line HTML heading is below the initial viewport. All 6 gallery cases passed. |

Reviewed 20 native screenshots from the two runs. All 231 focused Settings, keyboard, reader, wrapping and attachment tests passed. Local screenshot sheets and gallery summaries are in `ux-103-text-fix` under the session evidence directory. Live text-size changes with mail open, tab and scrolled-header reachability, and HTML zoom/reset at these sizes remain manual checks. This pass did not address compact inbox list density at 225%.

## Live Windows text size and HTML reader follow-up — 20 December 2026

Windows 11 x64 build 26300, current Release build, standard contrast, synthetic `html-only` demo. Opened the message, changed the Windows user text-size preference from 100% to 150% and then 225% with a settings-change broadcast, and kept the same Mail process at each window size. Restored the original system preference afterward.

| Window | Live text size | Header Tab | HTML zoom in / out / reset |
| --- | --- | --- | --- |
| 640×480 | 150% | Pass | 175% / 125% / 150% |
| 640×480 | 225% | Pass | 250% / 200% / 225% |
| 1100×720 | 150% | Pass | 175% / 125% / 150% |
| 1100×720 | 225% | Pass | 250% / 200% / 225% |

The open reader adopted both new default zoom values without reopening. Posted Tab reached Plain text, Zoom out, Reset HTML zoom, Zoom in, Load images, and Learn more with visible focus in all four cases. No recorded Tab stop was reported offscreen. UI Automation invoked Zoom in, Zoom out, and Reset, which returned to the current Windows text size from either direction. Remote images were left blocked. This run exercised the native controls through posted Tab and UI Automation. Physical shortcuts and the Settings slider gesture were outside this run.

The immediate 640×480/225% capture showed a blank HTML body while the later focused-header capture showed the message painted. The run did not measure repaint latency. Evidence includes native captures and focus traces in the session's `ux-103-live-text` directory.

## Compact HTML repaint follow-up — 20 December 2026

Windows 11 x64, 640×480, 150% display scaling, native Release build and the synthetic HTML-only message. Kept the reader open and sent no keyboard, pointer or UI Automation input after changing Windows text size from 150% to 225%. Focus remained on Read message. Compared the body pixels in timed native screenshots with the settled 225% frame.

- Before the fix, four of five trials captured blank body frames. The first matching settled captures completed 368–716 ms after starting the settings change, including the settings broadcast and capture overhead. The body recovered without a focus change.
- Background reflow reused the old tiles while it ran, then invalidated them before the new visible tiles were ready. The fix paints the visible tiles in the frame that commits a zoom reflow. Offscreen tiles continue to use background prefetch.
- After the fix, no sampled body was blank in five broadcast trials. The system-wide broadcast delayed the first capture variably and did not provide a useful app-only timing. In five additional trials with a nonblocking settings-change notification sent to Mail, the first capture already matched the settled body, completing 61–79 ms after starting the preference change. These are capture upper bounds. The original Windows preference was restored.
- Focused Windows tests passed 62/63. The simulated-scale preview frame-accounting test failed both with the fix and on a pre-fix rebuild. In the isolated runs it found no cached tile when sampled.

Evidence is in the session's `ux-103-repaint` directory, including timed screenshots and focus records.

## Native HTML preview frame accounting follow-up — 20 December 2026

The first native frame can precede rasterization of the visible HTML tiles. The simulated-scale test now waits for the viewport and an accounting frame, and reads cache and frame evidence together on the preview thread. The frame recorder attributes background uploads between frames to the next frame, which fixes the missing counts. The test still checks the exact tile count, pixel width, layout count and raster totals.

The full Windows Mail Release suite passed **360/360** with zero failures or skips in 5 minutes 1 second, including the native frame-accounting test. The rerun also verified the synthetic reader gallery after waiting for message loads and updating expectations for the attachment strip and large-text reader. The raster isolation test explicitly exercises Windows startup configuration because the test host does not run Mail's entry point. Local TRX: `tests/Broiler.Mail.Windows.Tests/TestResults/ux103-frame-accounting-complete.trx`.

## Windows x64 NativeAOT HTML performance rerun — 20 December 2026

Published unsigned validation build `0.1.0-preview.103` from `ca9c972` with working-tree changes including the repaint and frame-accounting fixes. Windows x64 NativeAOT package smoke, native dependency policy, renderer compatibility and SQLite-free audits passed. Archive SHA-256: `076FB3B16D9AB5EF6031A6B228836F51E682F79B16D3367A1826DA733280BBB5`.

Ran `Measure-UI.ps1 -Detail -Strict -Repeat 3 -Workloads long-html,preview-zoom` on that packaged executable with synthetic data, at 1100×720 DIPs in Light with 150% system display scaling. All six trials completed with zero unpainted steps and no missing data. Strict mode exited 1 for one budget miss.

| Workload | Frame build p95 (limit 8 ms) | Input to frame p95 (limit 16.7 ms) | Viewport ready p95 (tracked separately) |
| --- | ---: | ---: | ---: |
| Long HTML | 0.11 ms | 0.47 ms | 269.47 ms |
| Preview zoom | **601.57 ms** | 8.25 ms | 1524.74 ms |

Values are three-run medians. Long HTML passed all five applicable budgets, including cached-tile frame build (0.11 ms) and allocation (4.11 KB/frame p50). Zoom passed the input-to-frame and unpainted-step budgets. Its render-list phase reached 601.55 ms p95, and frames with tile raster or upload had 704.81 ms build p95 versus 4.47 ms for cached frames. The timings point to synchronous visible-tile raster work on the preview thread when zoom reflow commits. Keeping the body painted without moving raster back onto the UI thread remains open.

Evidence: `artifacts/ux-10.3/performance-html-frame-accounting/summary.md` and the six raw JSON reports beside it.

## Background HTML zoom tile handoff — 20 December 2026

The preview retains the previous visible tile textures while the new zoom layout's tiles rasterize on the background worker. It displays the new viewport when its visible tiles are ready. The retained textures are released when the handoff completes or the tile resources are invalidated.

Windows x64 NativeAOT validation build `0.1.0-preview.104` passed the synthetic package smoke and the native dependency, renderer compatibility and SQLite-free audits. Unsigned archive SHA-256: `B5B8DD52DD28476E376637A7905D24439C2D68C881110AABE6C86D775F45DA7D`.

Five additional native capture trials at 640×480 changed Windows text size from 150% to 225% with a system-wide settings notification. Mail reported 225% in all five. No captured body frame was blank and focus remained on Read message without input after the change. The first captures already matched the settled body, completing 276–409 ms after initiating the change, including the settings broadcast and capture overhead. The prior Windows preference was restored. Screenshots and focus traces are in the session's `ux-103-repaint/background-broadcast` directory.

All six strict synthetic benchmark trials completed with zero unpainted steps or missing data, on the same NativeAOT executable at 1100×720 DIPs, Light, and 150% system display scaling. The figures below are medians of three trials per workload.

| Workload | Frame build p95 (limit 8 ms) | Input to frame p95 (limit 16.7 ms) | Viewport ready p95 |
| --- | ---: | ---: | ---: |
| Long HTML | 0.12 ms | 0.51 ms | 329.30 ms |
| Preview zoom | 2.17 ms | **23.72 ms** | 967.93 ms |

The zoom frame-build budget passed, down from 601.57 ms. Strict mode still exited 1 for zoom input-to-frame latency. The three zoom input-to-frame p95 samples were 24.53, 23.72 and 2.76 ms. Viewport-ready latency is tracked separately. See `artifacts/ux-10.3/performance-html-background-tiles/summary.md` and the six raw reports.

## Preview zoom input latency follow-up — 20 December 2026

Zoom reflow now starts after the input-response frame is built. That frame reuses the visible HTML tiles. The previous viewport remains painted while background raster prepares the replacement tiles.

Windows x64 NativeAOT build `0.1.0-preview.105` passed the synthetic package smoke and dependency, renderer compatibility and SQLite-free audits. Unsigned archive SHA-256: `E702874AB108DF6ABDDEBB9F1EE057FF7B95F21B1BE8F4C0FD261C989D7E72ED`.

All six strict synthetic HTML trials passed with zero missing data and zero unpainted steps. Medians of three trials per workload, at 1100×720 DIPs, Light, and 150% system display scaling:

| Workload | Frame build p95 (limit 8 ms) | Input to frame p95 (limit 16.7 ms) | Viewport ready p95 |
| --- | ---: | ---: | ---: |
| Long HTML | 0.14 ms | 0.38 ms | 375.36 ms |
| Preview zoom | 2.65 ms | 4.39 ms | 1390.74 ms |

Full zoomed content took longer to become ready than in the preceding run (967.93 ms p95). Viewport readiness is tracked separately from the input-response frame. In five native 640×480 trials with a live Windows text-size change from 150% to 225%, no sampled HTML body frame was blank and focus stayed on Read message without input. The first captures completed 1034–2307 ms after initiating the system-wide settings broadcast, so they do not establish continuous paint between samples. The original Windows preference was restored.

Evidence: `artifacts/ux-10.3/performance-html-deferred-reflow/summary.md`, the six raw reports, and session captures under `ux-103-repaint/deferred-native`.

## HTML zoom viewport-ready follow-up — 20 December 2026

The raster worker prepares its own layout alongside the reader's reflow after the first zoom response frame. Visible tile requests still use the final viewport geometry, and the previous viewport remains painted until the replacement tiles are ready. The raster container stays on its worker thread.

Windows x64 NativeAOT build `0.1.0-preview.106` passed the synthetic package smoke and dependency, renderer compatibility and SQLite-free audits. Unsigned archive SHA-256: `C0C3433F85ED3B621ADBFCC75A54B8626079B1CBF0F8ABB580F5DA5D19FCA466`.

All six strict synthetic HTML trials passed with zero unpainted steps and no missing data. At 1100×720 DIPs, Light, and 150% system display scaling, zoom viewport-ready p95 dropped from 1390.74 ms to 1167.83 ms (16.0%). Input-to-frame p95 improved from 4.39 ms to 3.06 ms (16.7 ms limit) and frame-build p95 from 2.65 ms to 2.31 ms (8 ms limit). Long HTML logged 259.00 ms viewport-ready p95, 0.38 ms input-to-frame p95 and 0.09 ms frame-build p95. Values are medians of three trials per workload.

Five compact 640×480 native trials switched Windows text size from 150% to 225% without moving focus. No sampled HTML body frame was blank. One consecutive screenshot pair shows the retained old text and then the 225% tiles after handoff. The first matching settled captures completed 368–424 ms after starting the settings broadcast, including broadcast and capture overhead. The prior system preference was restored.

Evidence: `artifacts/ux-10.3/performance-html-parallel-layout/summary.md`, the six raw reports, and session captures under `ux-103-repaint/parallel-native`.

## Manual checks still open

- **H01-1–25** — Narrator and NVDA speech for the workspace, reader, composer, setup, settings and attachment workflow.
- **IME-1–8 and KEY-1–6** — physical Japanese/Chinese composition and German AltGr/dead keys, including shortcut isolation.
- **PTR-1–5, DPI-1–6, HC-1–5, TXT-1–2 and MOT-1** — touchpad and tilt wheel, real multi-monitor DPI, OS contrast/text size, and reduced motion.
- **ARM-2 and ARM-3 device checks** — physical foreground input and interactive demo parity, including IME, keyboard shortcuts, and display checks on Windows ARM64.
- **LIN-1 and AND-1** — Linux X11/Secret Service and Office launch, and Android device acceptance.
- **SMTP-1–5** — dedicated-provider sign-in checks for this revision, if included in the acceptance scope.

Steps and evidence requirements are in the [manual checklist](ui-manual-acceptance-checklist.md).
