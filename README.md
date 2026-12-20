# Broiler.Mail

A mail application built on .NET 10, Broiler.UI, and Broiler.Graphics. Windows
development builds include durable offline mail, inline HTML and account selection.
Mail rendering remains JavaScript-free by design.

Version 2 development includes secure SMTP sending, separate SMTP credentials, and a plain-text
composer with Reply, Reply all, and Forward. The active draft is saved locally and
recovered after restart. Sent copies can be provider-managed or appended via IMAP.
HTML preview is implemented with Broiler.HTML. Renderer process isolation remains
a release gate; current generated packages are unsigned validation builds.

See the [product completion roadmap](docs/product-completion-roadmap.md) for the active
plan: persistent downloaded mail, inline HTML, multiple accounts, everyday workflows,
and NativeAOT/platform releases. The [original roadmap](docs/roadmap.md) retains
historical milestones and acceptance context.

Windows now keeps received headers and opened message bodies in a versioned local
profile for offline reading. Mail uses Broiler.Data for its cache and verified
backups. Open legacy SQLite profiles and schema 1 backups with a compatible earlier
Mail version. Existing configuration/drafts are backed up and adopted
without changing account IDs. **Settings → Local mail storage** provides usage,
verified backups, restore into a separate profile, and recovery-backed cache cleanup.
It also controls cache quota and headers-only/save-on-open policy. The inbox's
**Download loaded messages** action explicitly keeps up to 500 loaded bodies offline,
with cancellation and retry that skips already saved bodies.
See [M1 persistence and recovery](docs/m1-persistence.md) for current limits and
remaining offline-download policies.

In the Windows reader, expand **Offline folders** to select up to eight folders per account, then choose **Download selected offline folders**. Each explicit batch covers up to 500 saved headers per unfinished folder. **Download next offline batch** continues into older saved headers; **Restart offline batches from newest** rechecks from the top without deleting mail. Persisted body-batch cursors advance only after success, and retry skips saved bodies. It does not receive headers or mirror whole folders. [Coverage and controls](docs/m1-selected-offline-folders.md).

The [component reuse review](docs/component-reuse-review.md) identifies code that
can move upstream and the recommended order for removing application workarounds.

The [refined UI/UX concept specification](docs/ui-ux-concept.md) defines the unified,
implementation-ready post-M4 interaction architecture, paired with the
[detailed UI/UX refinement roadmap](docs/ui-ux-roadmap.md) (`UX-M0`–`UX-M6`) and the
[26 November critical UI/UX review](docs/ui-ux-review-2026-11-26.md). Earlier historical UX baseline
records remain in the [experience roadmap](docs/experience-roadmap.md),
[native screenshot evidence](docs/ux-review-2026-09-30/README.md), and
[shared Broiler component roadmap](docs/broiler-experience-components-roadmap.md).

See the [roadmap status of 5 October](docs/roadmap-status-2026-10-05.md)
for historical implementation status, remaining work, and validation evidence at that date.
The [detailed UI implementation roadmap](docs/ui-implementation-roadmap.md) splits
the remaining interface work into tracked packages, delivery slices, and native acceptance checks.
Checks that need a person, particular hardware, or Windows settings are listed in the
[manual UI acceptance checklist](docs/ui-manual-acceptance-checklist.md).

The first three milestones are:

1. **Read mail:** settings, one account profile, and receiving messages.
2. **Send and preview:** sending messages and an HTML message preview.
3. **Multiple accounts:** independent mail accounts and clear sender selection.

## Build and run

The portable Windows x64 build is generated under
`artifacts/Broiler.Mail-0.1.0-preview.1-win-x64-self-contained/`. Open `Broiler.Mail.Windows.exe` from
that folder, or extract the matching ZIP. The NativeAOT executable needs no installed .NET runtime.
See [Start here / provider checklist](docs/version-2-acceptance.md).

Install the .NET 10 SDK pinned in `global.json`. The application supports Windows,
Linux x64 with X11/OpenGL, and Android. Dependencies restore from NuGet.org,
with versions pinned in `Directory.Packages.props`. Sibling Broiler checkouts and a local
package feed are not required. Android has a separate solution so the desktop solution
does not require the Android workload. See [Android build and device checks](docs/android.md).
See the [C-04 implementation notes](docs/c04-forms/README.md)
for validation evidence and remaining accessibility checks.

```powershell
dotnet restore Broiler.Mail.slnx
dotnet build Broiler.Mail.slnx --no-restore -c Release
dotnet run --project src/Broiler.Mail.Windows --no-build -c Release
```

Preview the complete UI with synthetic messages, without saved accounts or network:

```powershell
dotnet run --project src/Broiler.Mail.Windows --no-build -c Release -- --demo
```

The [WebAssembly fixture preview](src/Broiler.Mail.WebAssembly/README.md) runs the
shared Mail interface in a browser with synthetic messages. Open
`Broiler.WebAssembly.Mail.slnx` for the browser target. CI publishes this target and
uses headless Chromium to open a message, reply, and edit a draft.

For reproducible UI review, name a prepared fixture, for example
`--demo send-unknown --theme dark --size 640x480`. A named fixture opens synthetic state
with a fixed clock, names itself in the window title, and uses no network or saved data.
`--help` describes each of the 22 fixtures:

- Inbox: `inbox`, `empty`, `long-message`, `large-inbox`, `receive-error`, `receive-canceled`,
  `load-error`, `body-error`, `html-only`, `long-html`, `new-mail`.
- Account: `invalid-setup`, `test-canceled`, `smtp-test-failed`, `smtp-test-passed`.
- Settings: `save-error`.
- Compose: `large-draft`, `draft-invalid`, `draft-conflict`, `send-rejected`, `send-unknown`,
  `sent-copy-failed`.

Further demo options are `--theme light|dark|system`, `--size <width>x<height>` (640x480 to
7680x4320), `--text-scale <100-225>` (a system text size for the app alone; the Windows setting is
unchanged), `--contrast high` (the theme's high-contrast palette, as an active Windows contrast
theme selects it), and `--measure <workload>` with `--report <file.json>` and `--detail` for the
UI-12 measurements. Two options exist only for acceptance scripts; they simulate conditions and are
not settings. `--scale <100-300>` renders the main window at a simulated display scale, named in the
title; Windows' own scale is unchanged, and HTML preview windows keep it except in the preview
measurements. `--server-change vanish|outside|renumber`, with `new-mail` only, makes the next
receive delete the open message on the demo server, push it below the newest page, or renumber
the inbox.

Create a NativeAOT ZIP and SHA-256 checksum with PowerShell 7 and the Visual Studio
C++ desktop build tools (including the Windows SDK), on the matching Windows architecture:

```powershell
./scripts/Publish-Windows.ps1
```

The publisher includes dependency notices and smoke-tests the resulting executable.
`-Variant framework-dependent` builds the smaller IL package that runs on an installed
.NET 10 runtime instead (no C++ tools needed), and `-Version` overrides `BroilerMailVersion`
from `Directory.Build.props`.

The dispatch-only [Publish workflow](.github/workflows/publish.yml) runs the publishing scripts
for Windows (`win-x64` and `win-arm64` in both variants) and Android (ARM64 APK and App Bundle),
each on a runner of its own architecture, stamps them with the next `mail-v*` preview of `BroilerMailVersion`
([`eng/resolve-preview-version.mjs`](eng/resolve-preview-version.mjs)), tags the commit, and
drafts a GitHub pre-release carrying `Broiler.Mail-<version>-<runtime>-<variant>.zip`,
Android packages (`Broiler.Mail-<version>-android-arm64.apk` and `Broiler.Mail-<version>-all.aab`), and their
`.sha256` checksums ([`eng/release-draft.sh`](eng/release-draft.sh)). The draft stays private until
someone publishes it. Packages restore from nuget.org only; nothing is pushed to a feed.
See [hosting package integration](docs/hosting-packages.md) for package scope and validation.
`--data-directory <path>` selects an explicit configuration directory when running
the app for a separate test profile. Credentials still use their account-specific
Windows Credential Manager slots. `--help` lists startup options.

For diagnostics, `Broiler.Mail.log` records operational outcomes, including image
rejections and connection failures. `exceptions.log` records captured and unhandled
exceptions. Set `BROILER_MAIL_FIRST_CHANCE_LOGGING=1` before launch to include
first-chance exception stacks in `exceptions.log`.

To check application composition and render the inbox and all three dialogs without opening a window:

```powershell
dotnet run --project src/Broiler.Mail.Windows --no-build -c Release -- --smoke-test
```

The inbox is the main workspace. **File** opens a new message, the current draft,
or secondary mail views (**Outbox**, **Unified saved inbox**, **Saved originals**),
**Message** offers Reply, Reply all, and Forward, and **Tools** opens the **Account**
and **Settings** dialogs. The folder tree, list, and reader adapt to the available
width. Replies can open inline, and the desktop composer lets you browse while
a draft stays open.
Use the Save buttons to apply account or settings changes. Save account profiles
and their own passwords, test the IMAP connections, receive mail, and read messages.
Settings include a theme, Comfortable/Compact inbox row spacing, and initial window
size. Saving row spacing updates the inbox immediately without changing text size.
The executable retains console
output for startup diagnostics.

Tab / Shift+Tab traverses enabled controls and reveals fields below the fold.
F10 opens the menu; arrows and Enter select a command. Ctrl+1 returns to Inbox,
and Ctrl+2/3/4/5/6/7 opens Account/Settings/Compose/Outbox/Saved originals/Unified saved inbox. F5 receives mail from the inbox,
Ctrl+N starts a message. Ctrl+R replies, Ctrl+Shift+R replies to all, and Ctrl+L
(or Ctrl+Shift+F) forwards. Ctrl+F finds text in the open message and falls back
to saved-mail search when no message is open. Ctrl+K or Ctrl+E opens saved-mail
search directly. Escape
closes the active dialog, cancels an active connection test, or goes back from a narrow-window reader, Alt+Left goes back, and Enter on a selected inbox
message opens it. Shortcuts need their exact modifiers, so AltGr characters type normally.
F1 opens Keyboard Shortcuts in Settings. For current acceptance steps, see the
[Calm reader checklist](docs/ui-manual-acceptance-checklist.md). In the inline HTML reader, Ctrl+= (or Ctrl+Plus), Ctrl+- and
Ctrl+0 zoom in, zoom out, and reset, on the main keys or the number pad. Ctrl+wheel
zooms over the HTML body. Tab reveals links and Enter opens the focused link;
Space / Shift+Space pages the focused document. These reader shortcuts leave
dialogs, other editors, plain-text views and hidden reader panes alone. Text fields
support the Windows clipboard; password fields cannot copy or cut their contents.
The Windows host declares per-monitor DPI awareness and positions the default IME
composition window at the caret; the IME is off while a password field has the caret.
Minimum client size is 640×480 logical pixels.

## Set up and test an account

Windows' **Mail account** selector remembers the chosen account across restart.
**Add account** opens setup; saving adds and selects that identity. Close setup and
choose **Cancel new account** to abandon unsaved new details. Save existing account
edits before switching. Each account keeps its own credential bindings and cached
INBOX. A retained draft keeps its original sender; select that account again to send.
**Manage accounts** enables/disables the selected account and changes its order.
Disabling keeps cached mail, credentials and drafts; enabling starts no automatic
receive. **Remove account…** requires a second confirmation and a verified recovery
backup, with an explicit keep/forget-password choice. It retains downloaded mail
and refuses an account that owns a retained draft/submission record. Passwords are
not backed up; partial cleanup can leave an account listed with a password already
forgotten. See [account progress](docs/m3-account-collection.md).

1. Enter the email address, IMAP hostname, port, username, and TLS mode in **Account**.
   Choose the settings supplied by your mail provider, then select **Save account**.
2. Enter a password or provider-issued app password and select **Save password**.
   The field clears; the saved secret is kept in Windows Credential Manager.
3. Select **Test connection**. It checks encryption and authentication without
   selecting a mailbox or fetching messages. Use **Cancel test** to stop; a test
   also has a 20-second deadline.
4. Open **Inbox** and select **Receive mail**, then select a message to read it.
   Use **Load older** for another page and **Cancel** to stop a mail operation.
5. Use **Forget saved password** in Account to remove the saved IMAP credential.

Save profile edits before password operations or testing. Changing host, port,
username, TLS mode, or authentication invalidates the saved password binding;
save the password again for the new details. Display-name/email-only edits preserve
the binding. Entering a new password disables testing until it is explicitly saved
or the field is cleared. On restart the password field is blank, but testing can
use the existing saved credential.

Only password/app-password authentication is available. OAuth-only providers are
not supported yet. Certificate errors cannot be bypassed, and required STARTTLS
never falls back to plaintext authentication. Compatibility is verified against
the controlled local IMAP fixture; no public provider is advertised as validated.

## Configure outgoing mail (version 2 development)

In **Account → Outgoing mail setup**, choose **Configure SMTP**, enter the
provider's SMTP hostname, port, and username, then select **Save account**.
Choose **Required STARTTLS** (typically port 587) or **TLS** (typically port 465)
as directed by the provider; changing the mode does not automatically change the
port. Password/app-password is the available authentication choice. OAuth sign-in
is not implemented. These non-secret settings survive restart.

SMTP setup is optional. Existing profiles open with **Not configured**; selecting
that option and saving removes the outgoing configuration while retaining IMAP.
In the outgoing section, enter **SMTP password / app password** and choose **Save
SMTP password** after saving the account. It uses a separate, server-bound Windows
Credential Manager slot, even when your provider uses the same password for IMAP
and SMTP. The field clears after saving.

**Test connection** checks IMAP. **Test SMTP sign-in**, beside the SMTP password
buttons, is available once the SMTP password is saved and the SMTP password box is
empty. It signs in over TLS or required STARTTLS and then quits without sending a
message, so a pass proves the sign-in only, not delivery
([decision 0006](docs/decisions/0006-non-sending-smtp-test.md)). **Cancel test** or
Escape stops it, and it has a 20-second deadline. A test pressed with unsaved account
changes does not start and says what to do first. The result is not saved.

Use **Forget SMTP password** before removing SMTP setup or resetting the profile.
Changing the outgoing host, port, username, TLS mode, or authentication requires
saving its password again. IMAP credentials remain independent.

## Compose, reply, and forward (version 2 development)

Open **Compose** and choose **New message** after saving an account. Enter To, Cc,
Bcc, subject, and a multiline body. Separate recipients with commas; display names
such as `"Last, First" <person@example.test>` are accepted. **Check draft** validates
the fields without sending. A Bcc-only draft is allowed. The body uses
Broiler.UI.RichEdit for editing, scrolling, and undo, while the draft retains only
plain text. Enter adds a line; Tab moves to the next control.

For **Reply**, **Reply all**, or **Forward**, first select a message in Inbox and
wait for its body to load, then open Compose. Replies prefer Reply-To over From;
reply-all includes the original To/Cc recipients, removes duplicates and the
current account's address, and never copies received Bcc recipients. Reply thread
identifiers are included in outgoing MIME headers. Forward starts with empty recipient
fields and no reply-thread identifiers. Quotes identify truncated or HTML-derived
text. Forwarding a message with attachments offers **Include original attachments**;
nothing is attached unless you choose it.

**Unified saved inbox** (File → Other mail views / Ctrl+7) provides explicit offline browsing across configured accounts, including disabled accounts, with account-attributed rows and exact saved-text reading. It keeps the active account and pinned draft unchanged, never receives automatically, and shows up to 50 newest saved INBOX UIDs per account. [Coverage and limits](docs/m3-unified-saved-inbox.md).

**Saved originals** (File → Other mail views / Ctrl+6) also opens local `.eml` files of up to 12 MiB read-only: choose **Open .eml file…** there or File → **Open .eml file…** (Ctrl+O). The decoded message shows by default, with a raw-source toggle. Choose **Import opened original** separately to retain exact bytes for the selected account, then **List local imports** to reopen them. Imports use local identities, survive cache cleanup and are included in verified profile backups. Current local-import limits are 2 MiB per file and 16 files/4 MiB per profile; larger files can be viewed but not kept. File → **Save message as .eml…** (Ctrl+Shift+S) saves the open message's exact original to a file you choose. [Local opening/import details](docs/m4-local-originals.md).

One draft is active at a time. In the Windows profile-backed composer, expand **Saved drafts** to save and close it, start another message, or resume a saved draft. Resuming atomically saves any open draft first. Up to 20 other drafts/submission records fit in the library, within the shared 32 MiB draft-store limit (up to 4 files / 8 MiB of attachments per draft and 16 MiB of attachments across drafts; see [compose attachments](docs/m4-compose-attachments.md)). Account selection filters the library; each draft retains its original sender. Closing/reopening Compose or changing inbox selection keeps the active draft intact. [Multiple-draft details and compatibility](docs/m4-multiple-drafts.md).
Use **Discard draft** before starting another composition. The displayed sender is
fixed when the draft starts; changing the saved email address does not silently
change that draft's sender. Edits are automatically saved, including incomplete
recipient fields, and Compose opens with the recovered draft after restart.
**Save draft** retries a failed save. The storage status confirms when the latest
edits are saved; normal window closing waits for saving and keeps the window open
if it fails. Forced termination can lose edits that have not finished saving.

The active draft is stored in `drafts.json` in the selected data directory. This
file contains readable message text and recipients, including Bcc; it is not an
encrypted credential store. A corrupt file or a conflicting write from another
instance produces an error instead of overwriting saved work. Copy unsaved edits
before resolving a conflict and restarting. **Discard draft** removes the saved
composition only after a successful write. Demo mode keeps drafts in memory only.

Submission status and storage status are shown separately. The lifecycle supports
sending, accepted, failed, and unknown outcomes; an interrupted sending record
recovers as unknown and is never automatically retried. **Send** validates the draft,
saves submission intent, and connects to the configured SMTP server. The operation
has a 20-second deadline and requires TLS or STARTTLS with valid certificates.
Bcc addresses are included in the SMTP envelope and omitted from message headers.
Accepted means the server accepted the message, not that it reached the recipient.

Accepted and unknown drafts remain available to read/copy but cannot be resent.
An unknown result requires checking with the recipient/provider before composing
another copy. A definite failure retains an editable draft for an explicit retry.
Choose **Sent-copy handling** in Account after checking your provider's behavior:

- **Not configured** (the default): no app copy is attempted.
- **Provider saves a copy automatically**: Broiler.Mail does not append a duplicate
  or claim it has verified the provider's copy.
- **Broiler.Mail appends one copy via IMAP**: enter the exact path of an existing
  folder and save the account. This uses the saved IMAP password and a separate
  20-second deadline after SMTP acceptance. No folder is created automatically.

The separate Sent-copy status shows saving, saved, failed, or unknown. The private
copy retains Bcc recipients; delivered mail still omits the Bcc header. A failed
copy does not change SMTP acceptance or enable resending. An interrupted or uncertain
copy is never automatically retried, including after restart. Check the folder and
use the retained local composition for manual recovery. Disabling SMTP setup also
clears its saved Sent-copy policy. See the [SMTP provider checklist](docs/version-2-smtp-checklist.md).
Demo mode never enables sending or contacts a server.

## Receive and read mail

Receiving uses the saved account profile. The inbox loads the newest 50 messages
by IMAP arrival order, with sender, subject, and read/unread rows. Selecting a row
loads its body and shows the received date and full bounded header text. Reading
uses read-only access and leaves the server's read/unread flags unchanged. **Read
message** retries a failed or canceled body request. **Receive mail** replaces the
loaded list; a failed refresh keeps the previous list visible.

Windows prefers available HTML inside the normal reading pane using Broiler.HTML.
**Plain text / HTML** switches views and remembers the preference across restarts.
The HTML page follows light, dark and high-contrast application palettes, retaining
reading position and custom zoom when appearance changes.
The text alternative includes labeled extraction for HTML-only mail and supports
selection/copy. Attachment-only mail has an explicit empty text state.
Restricted markup and bounded CID images render; automatic remote resources and
scripts stay blocked. Deliberately activated HTTP(S) links open in the system browser.
The renderer shares the application process; the
[renderer security gate](docs/html-renderer-security.md) remains open.
Inline **Zoom out**, percentage/reset, and **Zoom in** controls cover 50–300 percent
and start at the system text scale. Managed rendering failures fall back to text.
**Load remote images** asks the controlled broker to fetch images for the open
message, with a privacy explanation, cancellation and partial retry. Permission
resets when the reader is replaced; these images are not saved in the mail cache.
Broader networking/TLS and full native UI acceptance remain M2 work;
the older pop-out preview is retained for measurement tools. See [M2 progress](docs/m2-inline-reader.md).

Current limits: 50 headers per page, 500 loaded headers per session, 12 MiB per raw
message/exported or opened local `.eml` original including attachments (2 MiB for keeping a local `.eml` import in the profile), and a 32,000-character text preview (with up to 1,048,576 characters retained in cache v4 for search). Larger messages
show an error; long text shows a truncation notice. At the session limit, an information
notice above the list says so. Bodies are fetched only on
selection or explicit **Download loaded messages**. Windows saves headers and,
according to the configured download policy, decoded bodies/CID images to the local
profile. Saved bodies remain readable after restart without a connection.
Messages with attachments show a paperclip in the list and an attachment strip above the reader body; **Save as…** and **Save all…** save to files you choose, never replace an existing file, and do not use the profile's export quotas. Received attachments can also be inventoried and saved from verified exported `.eml` originals (see [received attachments](docs/m4-received-attachments.md)), and Compose supports up to four attached files / 8 MiB per draft ([compose attachments](docs/m4-compose-attachments.md)).

Each network operation has a 20-second deadline. If messages arrive or disappear
between pages, **Load older** asks you to receive again. A changed mailbox identity
or deleted message cannot silently open a different message. Saving a changed
account profile clears the loaded mail and cancels pending requests.

Run the automated suite on Windows:

```powershell
dotnet test Broiler.Mail.slnx --no-restore -c Release
```

The IMAP and SMTP tests use loopback-only TLS fixtures. The Windows tests create/update/read/
delete synthetic credentials under random account IDs and clean up in `finally`
blocks; they never enumerate or access existing user credentials. Some Windows tests
show a window briefly. The headless
`--smoke-test` does not access credentials or make network connections.

The per-declaration assurance record (generated source headers, `CODE-ASSURANCE.md`,
`HUMAN_REVIEW.md` and `hairs.manifest.json`) must match the code; CI's **Code assurance (Hairs)**
job fails when it does not. After changing code under `src/`, regenerate it and commit the result:

```powershell
dotnet tool restore
dotnet tool run hairs -- assurance generate --root .
dotnet tool run hairs -- assurance check --root .
```

The check also lists relevant code with no assessment yet (rule J1). CI counts those but does not
fail on them; `hairs assurance list` and `insert` add assessments.

## UI acceptance and measurement scripts

Each script publishes the app as NativeAOT unless `-Executable` names a build, runs demo
fixtures, and writes its results and `summary.md` to `-Output` (by default a dated folder under
`artifacts/`). Accept-UI and Accept-Refresh post input to the demo window, so they do not take
keyboard focus from other applications, although each window shows briefly; their summaries
name the revision, packages, and display scale.

- `scripts/Accept-UI.ps1` runs every fixture that `--help` lists at 640×480, 1100×720, and
  1920×1080 in light and dark (132 runs). Each run saves a screenshot, checks the UI
  Automation tree for unnamed, cut-off, or overlapping controls, walks Tab, and checks the
  exit code and stderr. `-Scenarios`, `-Sizes`, `-Themes`, `-TabSteps`, and
  `-SettleMilliseconds` narrow or slow a run; `-TextScale <100-225>` and `-HighContrast` pass
  `--text-scale` and `--contrast high`; `-OpenReader` also opens the selected message, checks
  the reader, and saves `<run>-reader.png`.
- `scripts/Accept-Refresh.ps1` runs `new-mail` with each `--server-change` variant
  (`-Variants kept,vanish,outside,renumber`, `-Size`, `-Theme`) and checks that a receive keeps
  the selected row, the list position, and the reader, or explains why the open message closed
  or left the newest page. It also checks the Reply focus round trip. With Broiler.Hosting
  preview.5, the round trip through UI Automation tab selection still ends on the tab
  (`RETURN_FOCUS_AUTOMATION`).
- `scripts/Measure-UI.ps1` runs the UI-12 workloads (`idle`, `scroll`, `select`, `type`,
  `theme`, `resize`, `splitter`, `long-html`, `preview-zoom`) `-Repeat` times (default 3) and
  compares them with the proposed budgets in `scripts/ui-budgets.json` (`-Budgets`). `-Workloads`
  selects workloads; `-Scales 100,200` runs them at simulated render scales, which are not real
  DPI evidence; `-Detail` adds phase timers; `-Theme` and `-Size` set the window. Budgets are
  report-only: `-Strict` exits with 1 when a result is over budget or has no data. `-Evaluate
  <folder>` summarizes stored reports without running the app. Leave the machine otherwise
  idle while it measures.

Results and their limits are recorded in the UI acceptance records of
[2 October](docs/ui-acceptance-2026-10-02.md) and [5 October](docs/ui-acceptance-2026-10-05.md),
and in the [performance baseline](docs/ui-performance-baseline-2026-10-02.md) and the
[5 October performance record](docs/ui-performance-2026-10-05.md).

## Projects

| Project | Responsibility |
| --- | --- |
| `Broiler.Mail.Core` | Account/settings/message models and service interfaces; no UI or platform dependencies. |
| `Broiler.Mail.Application` | Broiler.UI views, configuration workflows, application composition, and preview boundary. |
| `Broiler.Mail.Infrastructure` | Versioned JSON persistence, IMAP reading and Sent-copy append, SMTP sending and the non-sending sign-in test, MIME handling, and text extraction. |
| `Broiler.Mail.Windows` | Entry point, dependency wiring, Direct2D host, HTML preview window, demo gallery, UI-12 measurement harness, and Windows Credential Manager adapter. |
| `Broiler.Mail.Linux` | X11/EGL desktop host, published as a self-contained single-file application. See [Linux build notes](docs/linux-host.md). |
| `Broiler.Mail.WebAssembly` | Browser host for the shared Mail UI with synthetic mail, in-memory drafts, and disabled sending. |
| `Broiler.Mail.Tests` | Persistence, configuration/credential/inbox workflows, MIME fixtures, and controlled IMAP/TLS tests. |
| `Broiler.Mail.Windows.Tests` | Native credential storage, window-close draft saving, posted native input and IME messages, DPI changes and window geometry, HTML preview and zoom, demo gallery, and measurement tests. |

Package versions are pinned centrally in `Directory.Packages.props`. Shared compiler
settings live in `Directory.Build.props` and SDK selection lives in `global.json`.

## Current implementation status

Account setup saves display name, email address, IMAP host/port, username, and TLS
mode. It validates input and preserves account identity when edited. Settings save
System/Light/Dark theme and initial window dimensions; these apply on restart.
The Windows host forwards input and posts asynchronous save results to its UI thread.

Configuration is stored in `%LOCALAPPDATA%\Broiler.Mail\accounts.json` and
`settings.json`; the active composition uses `drafts.json`. All use a versioned
format and same-directory file replacement.
Writes are serialized with a lock file. Missing files use defaults; corrupt,
unsupported, or unreadable files produce visible errors and disable saving for
that form. Repair/restore the affected file and restart. To reset it intentionally,
move that file to a backup location before restarting; the app does not reset it
automatically. The startup console prints the data directory.

Passwords are stored as user-protected Windows generic credentials under
`Broiler.Mail/<account-id>/Imap` and `Broiler.Mail/<account-id>/Smtp`. A fingerprint binds each credential to its server
configuration. Re-saving replaces that account/protocol slot; no old password
history is kept. Profile JSON and application diagnostics contain no passwords.
Removing/resetting profile JSON does not remove Windows credentials: use **Forget
saved password** and **Forget SMTP password** before resetting, or remove the corresponding Broiler.Mail entries
in Windows Credential Manager afterward.

Version 2 adds SMTP outgoing mail configuration, the plain-text composer with
reply and forward threading, durable draft recovery, secure SMTP submission with
configurable Sent-copy handling, and HTML preview with a plain-text toggle,
page zoom, and bounded inline images. The Account dialog also tests the SMTP sign-in
without sending. OAuth enum values describe future configuration only.
The current HTML preview runs inside the mail process; OS process isolation remains
an open [security gate](docs/html-renderer-security.md). Passing preview fixtures
does not establish containment of a compromised renderer. Live-provider testing
remains with the user using the [SMTP checklist](docs/version-2-smtp-checklist.md).
The UI Automation tree is checked automatically; a screen-reader pass (H-01) and the
other checks in the [manual UI acceptance checklist](docs/ui-manual-acceptance-checklist.md)
remain.

See [architecture and implementation notes](docs/architecture.md) for dependency
boundaries, security policies, and roadmap progress.

The [cross-platform roadmap](docs/cross-platform-roadmap.md) starts with the
[Phase 0 foundation](docs/phase-0-foundation.md): pinned package/API verification,
shared Linux/Windows CI, Windows host tests, and unsigned validation packages.
Hosted Linux and ARM64 results remain pending until that workflow runs.

Licensed under [Apache License 2.0](LICENSE).
