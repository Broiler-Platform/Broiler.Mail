# Broiler Mail WebAssembly fixture

This target runs the same Mail shell, inbox, reader and composer as the native app using Broiler.Graphics Canvas rendering. The fixture loads four synthetic inbox messages with previews, two messages in other folders, and one saved original. Saved mail, drafts, settings, and contacts live in memory. The search field filters loaded messages by sender, subject, and preview text. Enter opens the first match and Clear resets the filter and returns focus to the field. Escape also clears the focused field. There is no production transport, credential store or native profile reference. The default fixture disables Send. The `?smoke=compose-send` scenario exercises the composer with two synthetic sender addresses and a sender that records an in-memory result only for the fixture's own recipient. The `?smoke=account-setup` scenario starts from an empty account and simulates saving profiles, credential presence, and sign-ins in memory. It does not retain password values. The Content Security Policy restricts requests to the preview origin.

The browser bootstrap uses JavaScript for input, viewport sizing and the .NET runtime. The fixture only displays plain-text messages.

## Publish and test

From the Broiler.Mail repository root, use a .NET 10 SDK with its matching `wasm-tools` workload. Open `Broiler.WebAssembly.Mail.slnx` to work on the browser target. The WebAssembly workload is only required for the browser target.

```powershell
dotnet workload install wasm-tools
dotnet restore Broiler.WebAssembly.Mail.slnx
dotnet publish src/Broiler.Mail.WebAssembly --no-restore -c Release -o artifacts/mail-browser
npm --prefix eng/web ci
npm --prefix eng/web exec -- playwright install chromium
node eng/web/smoke.mjs artifacts/mail-browser/wwwroot artifacts/mail-browser-tests
```

The smoke script serves the published app under a loopback subpath. It checks the preview rows, filters by preview text, sender, and subject, captures the no-match state, and opens a filtered result. It also checks the compact inbox search. The rest of the smoke test clicks an inbox row, checks the reader in light, dark, and forced-colors modes, returns to the list and reopens the message at a compact width, clicks Reply, verifies that the original stays visible above the draft, edits the draft, closes and reopens it at a compact width, checks that Send stays disabled, and rejects requests outside the preview. It also opens the folder drawer, reads a nested folder offline, opens Outbox and Saved Originals inline, and jumps from Unified Saved Inbox to the owning inbox. It saves wide light and dark reader screenshots, workspace screenshots, compact inbox and reader screenshots, wide and compact inline reply screenshots, and a JSON report. The optional `?smoke` observer only exposes synthetic fixture state. The test drives input through Chromium. It saves a synthetic sender with Save contact and checks that To, Cc, and Bcc suggest the saved address. It also checks the From selector and blank-subject warning in the simulated-submission scenario and captures both states.

The `WebAssembly fixture (Chromium)` CI job uploads the static preview as `mail-webassembly-fixture` on success and saves any screenshots and the smoke report in `mail-webassembly-test-evidence`.

For interactive use, serve the contents of `artifacts/mail-browser/wwwroot` with a local static HTTP server. The URL must use HTTP or HTTPS so the runtime can fetch its assets.

The `?smoke=batch-triage` scenario exercises inbox multi-select and the real batch summary with in-memory flag, move, and delete services. Chromium captures wide and compact summaries, progress, cancellation, partial failure, and the permanent-delete confirmation.

## Verification

The trimmed `net10.0` publish passed in headless Chromium 156 with the .NET 10.0.16 browser runtime. The development machine used SDK 11.0.101 and ran the WebAssembly and linker build tasks in process because MSBuild could not spawn the task host in that environment. Regular builds with a matching browser workload use the commands above.

The fixture focuses on opening, reading and composing plain-text mail. It does not expose a browser accessibility tree for the Canvas controls or a browser file picker. Native host and provider behavior have separate acceptance coverage.
