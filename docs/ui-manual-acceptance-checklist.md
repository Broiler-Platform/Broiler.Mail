# Calm reader manual acceptance checklist

Use this checklist for UX-M6 manual acceptance. Record the current revision, package versions, and results for each platform. The [October acceptance record](ui-acceptance-2026-10-05.md) preserves earlier evidence. The [fixture-only browser smoke](../src/Broiler.Mail.WebAssembly/README.md) complements these checks, which require native hosts, assistive technology, or physical input.

## Build and prepare

- Publish the current Windows revision with [Publish-Windows.ps1](../scripts/Publish-Windows.ps1). Use `-Runtime win-x64` or `-Runtime win-arm64` from a matching Windows .NET process with the NativeAOT build tools. Record the versions in [Directory.Packages.props](../Directory.Packages.props).
- Start `Broiler.Mail.Windows.exe --demo inbox`, or substitute a scenario below. Use `--size 640x480` for the compact workflow. For display and accessibility tests, change the actual OS settings.
- Use synthetic data for routine checks. For provider checks, use a dedicated test mailbox and a separate `--data-directory`. Keep credentials and message contents out of the acceptance record.
- Use [Accept-UI](../scripts/Accept-UI.ps1), [Probe-Uia](../scripts/Probe-Uia.ps1), and [Record-Uia](../scripts/Record-Uia.ps1) with `-Executable <exe>` to collect automated evidence. The UIA transcript walks cover the inbox and composer. Compare focus and announcements with actual screen-reader speech.

## Record results

Record the date, tester, exact build and packages, OS and architecture, display scaling and text size, contrast theme, input devices and layouts, and screen reader version. Use one result per check and platform, with Pass, Fail, or Not run. For failures, include reproduction steps, expected and actual output, and a screenshot or transcript where useful.

## H-01 screen readers

Run with Narrator and NVDA at 1100×720. Repeat the compact flow at 640×480. Tab through visible controls, and check that focus, selection, expanded state, and actionable errors are announced once.

### Inbox and workspace

- [ ] **H01-1** In `--demo inbox`, press F10. Check the File, Edit, View, Message, Tools, and Help menus. Navigate the folder tree, list, and reader. Resize through three-, two-, and one-pane layouts and verify the Folders control restores access to the tree.
- [ ] **H01-2** Use Up/Down in the message list. Check sender, subject, received date, and read state.
- [ ] **H01-3** Select a row with the screen reader. Extend selection with Shift+Arrow, use Ctrl+A for loaded rows, and open the context menu with Menu or Shift+F10. Check the batch summary and focus restoration with Escape.
- [ ] **H01-4** Press F5. Check the receive result, selection continuity, and scroll position.
- [ ] **H01-5** In `large-inbox`, load older rows to the session limit. Check that the limit and available next actions are announced.
- [ ] **H01-6** In `receive-error`, `receive-canceled`, and `load-error`, check the inline notice and reachable Retry. Open Unified Saved Inbox, Outbox, and Saved Originals from the workspace. Check list navigation and returning to Inbox.

### Reader

- [ ] **H01-7** Open a message with Enter. Check subject, sender, and date. Use Ctrl+F for inline Find, Enter/F3 for the next match, and Escape to close Find. Use Ctrl+K for saved-mail search and Ctrl+L for Forward.
- [ ] **H01-8** In `long-message`, scroll the reader, select and copy text, and return from Find to the original message. Verify the reader keeps its place.
- [ ] **H01-9** In `body-error`, check that the message error and Retry are announced in the reader.
- [ ] **H01-10** At 640×480, open a row and use Back to inbox. Check that focus returns to the list and the row remains selected. Type in the loaded-message filter, open a result with Enter, and clear the filter with Escape.

### Composer

- [ ] **H01-11** Reply inline from Inbox. Verify the original stays visible and the draft body receives focus. Open Reply details and check recipient autocomplete, From, Subject, Cc/Bcc, and attachment controls.
- [ ] **H01-12** Start a new modeless draft. Use Browse inbox, open a message, then Return to draft. Verify text survives, and use Ctrl+S to save the active draft.
- [ ] **H01-13** In `draft-invalid`, choose Check draft. Verify that focus and the validation message identify To.
- [ ] **H01-14** Correct To and check again. In a synthetic scenario with sending enabled, verify Ctrl+Enter uses the same blank-subject and attachment confirmation as Send.
- [ ] **H01-15** Review `send-rejected`, `send-unknown`, and `draft-conflict`. Verify feedback distinguishes submission, local draft, and Sent-copy outcomes. Check that uncertain submission requires review.

### Account and settings

- [ ] **H01-16** In `invalid-setup`, verify the invalid field and its description.
- [ ] **H01-17** In `smtp-test-passed`, inspect Incoming (IMAP) and Outgoing (SMTP). Check masked passwords, TLS/port defaults, and the one-pass Save account flow.
- [ ] **H01-18** Run Test SMTP sign-in. Verify the result is announced and the action sends no message.
- [ ] **H01-19** In `smtp-test-failed`, check the SMTP error and retained setup fields.
- [ ] **H01-20** In `test-canceled`, cancel a test, change a field, and close Account. Check the unsaved-changes choices and focus after Keep editing.
- [ ] **H01-21** Open Settings with Ctrl+3. Check all four settings tabs. In Reading & Composing, verify the format, delayed mark-read and single-key preferences. Open Storage, Offline & Backups and inspect available actions. In `save-error`, check that the save failure is announced.

### Inline HTML and attachments

- [ ] **H01-22** At both widths, check labels, focus indicators, clipping, and accessible names for icon-only buttons across the workspace, context menus, and dialogs.
- [ ] **H01-23** In `html-only`, open the message inline. Check links, text selection and copy, and the Plain text / HTML toggle. Confirm link activation goes through the host.
- [ ] **H01-24** Use Ctrl+=, Ctrl+-, and Ctrl+0 on the inline HTML document. With a remote-image fixture, check the inline consent and Block remote images again. Check that reading alone makes no remote image request.
- [ ] **H01-25** Open a fixture with attachments. Check the list indicator and inline strip, then use Save as and cancel the picker. Verify focus returns to the action and the message stays open.

## IME (Japanese and Chinese)

Add Japanese (Microsoft IME) and Chinese (Simplified, Microsoft Pinyin) in Settings > Time &
language > Language & region. Use `--demo large-draft`, or `--demo` and then Compose > New
message. Type in the body ("Message") and in To, for example "nihon" (Japanese) or "zhongwen"
(Pinyin).

- [ ] **IME-1** Start a composition.
  - Expected: the composition text is drawn inline at the caret, in the field's font.
- [ ] **IME-2** Repeat with inline Reply and with a modeless composer in its own window.
  - Expected: one inline composition at the active caret and one candidate list.

- [ ] **IME-3** Press Space to open the candidates and choose one.
  - Expected: the candidate list opens next to the composition without covering it, and arrow
    keys and numbers choose a candidate.
- [ ] **IME-4** Commit with Enter, then type one more character at once.
  - Expected: the committed text (for example 日本) appears exactly once, and the character typed
    straight after it is typed too.
- [ ] **IME-5** Start a composition and press Escape.
  - Expected: the composition goes, the draft is as it was, and nothing else reacts to Escape.
- [ ] **IME-6** Type a few plain characters, start a composition at once, keep it open until
  the draft shows it is saved, then commit.
  - Expected: the composition survives the autosave and the status update; the commit appears once
    and is saved.
- [ ] **IME-7** After IME-6, press Ctrl+Z, then Ctrl+Y.
  - Expected: Ctrl+Z removes the committed text (record whether in one step), Ctrl+Y restores it,
    the text typed before is unchanged, and the draft is saved again.
- [ ] **IME-8** With the IME on, move into Password / app password and type.
  - Expected: plain characters, no composition, and no IME window showing what was typed.
  - Check that the IME also stays off on the message list, reader text, and buttons.

## Keyboard layout (German)

Add German (Germany) and use a physical German keyboard where possible. Compare each result with
Notepad on the same layout.

- [ ] **KEY-1** In To and in the body: AltGr+Q, AltGr+E, AltGr+2, AltGr+7, AltGr+8, AltGr+9,
  AltGr+0, AltGr+ß, AltGr++.
  - Expected: @, €, ², {, [, ], }, \, ~, each typed once; no shortcut fires (AltGr+2 does not open
    Account).
- [ ] **KEY-2** Dead keys in the body: ^ then e, ´ then e, ` (Shift+´) then a, ^ then Space,
  ^ then n.
  - Expected: the same characters as Notepad types, each once.
- [ ] **KEY-3** Ctrl+2 and Ctrl+4.
  - Expected: Account and Compose open; the shortcuts need their exact modifiers.
- [ ] **KEY-4** In the inline HTML reader: Ctrl with the + key, Ctrl with the - key, Ctrl+0, and
  the same on the number pad; then AltGr++.
  - Expected: zoom in, zoom out, reset; AltGr++ does not zoom.
- [ ] **KEY-5** In the composer body: Alt+F and Alt+Space.
  - Expected: nothing is typed; Alt+Space opens the window menu; an Alt+letter may beep.


- [ ] **KEY-6** With single-key triage off, use list type-ahead. Turn it on and test E/S/U/R/A/F in the list and reader, then type the same letters in the inbox filter, To, and draft body. Check that editable fields receive text and that Ctrl+Q and Ctrl+Shift+G leave mail unchanged while editing. Verify F1 opens Keyboard Shortcuts.

## Touchpad and tilt wheel

Use a precision touchpad and a mouse with a tilting wheel. Record the touchpad's scrolling
direction setting.

- [ ] **PTR-1** Two-finger scrolling over the message list, the reader, the composer body,
  and the Account form.
  - Expected: smooth scrolling in proportion to the movement, in the direction set for the
    touchpad, stopping when the fingers stop.
- [ ] **PTR-2** One wheel notch over the list and the reader.
  - Expected: one step per notch, not two.
- [ ] **PTR-3** Over inline HTML, Ctrl with two-finger scrolling, then a pinch.
  - Expected: Ctrl with scrolling zooms in whole steps, with small movements adding up; turning the
    other way starts again. Mail handles only Ctrl+wheel; record whether a pinch zooms (Windows
    usually delivers it as Ctrl+wheel).
- [ ] **PTR-4** `--demo html-only`, open the inline HTML message, zoom to 300 %, then tilt the
  wheel right and left, and swipe sideways on the touchpad.
  - Expected: tilting right shows content further right, as in other applications; the touchpad
    moves the same way as in other applications. Shift+wheel scrolls sideways correctly.

- [ ] **PTR-5** Tilt the wheel over the main window's reader.
  - Expected: nothing moves sideways, because the reader wraps its text, and nothing else reacts.

## Display scale and monitors

Set Settings > System > Display > Scale. Use 100 % and 200 % on one monitor, and two monitors with
different scales if available. Have a message open, a draft open, and inline HTML visible.

- [ ] **DPI-1** Start Mail at 100 %, then at 200 %.
  - Expected: sharp text, the same layout in DIPs as at 150 %, the 640×480 minimum size, and sharp
    preview tiles.
- [ ] **DPI-2** Change the scale while Mail runs, without moving the window.
  - Expected: Mail redraws at the new scale without a restart; the compact or split layout follows
    the width in DIPs; focus, the selected message, the reader's scroll position, and the draft's
    text selection stay.
  - Known: a scale change outside a move is remembered only when the window closes or changes
    state.
- [ ] **DPI-3** Drag the window from one monitor to another with a different scale, and
  back. Repeat with the separate modeless composer.
  - Expected: the same as DPI-2, with no flicker loop at the monitor edge; inline HTML redraws
    sharply at the new scale and keeps its zoom.
- [ ] **DPI-4** Close Mail on a monitor whose scale differs from the primary monitor's, and
  start it again; repeat with the window maximized.
  - Expected: it opens on that monitor at the same position and size in DIPs, or maximized, and
    restoring a maximized window gives the remembered size. The splitter keeps its position. This
    is unit-tested only so far.
- [ ] **DPI-5** With the window on the second monitor, disconnect that monitor; then close
  Mail and start it with the monitor still disconnected; then reconnect it and start again.
  - Expected: after the disconnect, Windows moves the window and Mail stays usable with its focus;
    on the next start the window opens on a remaining monitor with its title bar reachable.
    Record what happens after reconnecting.
- [ ] **DPI-6** At 100 % and at 200 %, compose with an IME in the body and in To.
  - Expected: the composition and candidates are placed at the caret (checked only by tests with
    an injected scale of 100, 150, and 200 %, not on a real display).

## Contrast themes, text size, and motion

### Contrast themes

Turn on Aquatic, Desert, Dusk, and Night sky in turn (Settings > Accessibility > Contrast themes),
once before starting Mail and once while it runs.

- [ ] **HC-1** Inspect the workspace, reader, modeless composer, inline HTML, and settings tabs under each contrast theme. Check text, buttons, status, and icon contrast.
- [ ] **HC-2** Select inbox rows and text in the reader and draft. Check that selection, focus, unread marks, and stars remain distinguishable.
- [ ] **HC-3** Tab to Save account, Send, Test connection, a message row, and a settings tab. Hover each focused button and check that its focus ring stays visible.
- [ ] **HC-4** Look at unavailable buttons, errors, warnings, confirmations, and the inbox
  notice (`receive-error`, `draft-invalid`, `send-rejected`).
  - Expected: all readable and distinguishable.
  - Record whether scroll bar thumbs are easy to see; their color in contrast themes is an open
    decision.
- [ ] **HC-5** Turn the contrast theme off while Mail runs.
  - Expected: Mail returns to the theme chosen in Settings without a restart.

### Text size

- [ ] **TXT-1** Settings > Accessibility > Text size: 150 %, then 225 %, while Mail runs, at
  1100×720 and 640×480.
  - Expected: text grows without a restart; tab names, rows, the reader header, the forms, and the
    footer are not cut off, as in the `--text-scale` captures. At 640×480 with 200 % or more, the
    compact reader keeps about two lines of text (known).
- [ ] **TXT-2** Change text size with inline HTML visible. Check layout reflow and reader zoom and reset. Switch to plain text and verify that the body and inline controls remain reachable.

### Reduced motion

- [ ] **MOT-1** Turn Settings > Accessibility > Visual effects > Animation effects off and on
  while Mail runs; switch tabs, open and close Cc and Bcc, select messages, and change the theme.
  - Expected: nothing in Mail animates with either setting, and switching the setting changes
    nothing visible. Record any unexpected motion. A timed confirmation may still dismiss itself.

## ARM64

On a Windows 11 ARM64 machine with the .NET 10 SDK, PowerShell 7, and the Visual Studio C++
desktop build tools (including the Windows SDK). The hosted ARM64 runner has exercised synthetic desktop scenarios. Interactive sign-off and gallery findings are tracked below.

- [x] **ARM-1** NativeAOT publish and synthetic smoke passed on the [Windows ARM64 CI runner](https://github.com/Broiler-Platform/Broiler.Mail/actions/runs/50604601293).
  - Expected: the publish succeeds, including its smoke test of the executable.
- [ ] **ARM-2** Start the ARM64 executable, then `--demo`: receive, read, compose, open and
  zoom inline HTML, change the theme, and close.
  - Expected: the same behaviour as on x64.
- [ ] **ARM-3** `scripts/Accept-UI.ps1 -Executable <the ARM64 exe>` (the script's own
  publish is x64 only).
  - Expected: no automated findings, as on x64; the summary names the architecture.
  - Do the IME, keyboard, and display checks the machine allows.

## Live SMTP sign-in test

SMTP-1 to SMTP-3 are step 2 of the [SMTP checklist](version-2-smtp-checklist.md), split into
result IDs; SMTP-4 and SMTP-5 go beyond that step and are not in the SMTP checklist yet. Use a
dedicated test mailbox and a separate profile (`--data-directory`).

- [ ] **SMTP-1** In Account > Outgoing mail setup, choose Configure SMTP with the provider's
  host, port 465, and TLS; save the account with its SMTP password, and select Test SMTP sign-in.
  - Expected: "Signing in to the SMTP server… No message is sent.", then "Done — Outgoing sign-in
    tested; no message was sent." on the outgoing line. No message arrives anywhere, and no Sent
    item appears.
- [ ] **SMTP-2** The same with port 587 and Required STARTTLS.
  - Expected: as SMTP-1.
- [ ] **SMTP-3** Save a wrong SMTP password and test; then save the correct one again.
  - Expected: a rejected sign-in, not a connection or certificate problem; no message is sent.
- [ ] **SMTP-4** Test port 465 with Required STARTTLS, and port 587 with TLS.
  - Expected: a failure that names the server, the port, and the connection security, or a
    timeout; never a pass. Record the wording.
- [ ] **SMTP-5** Run Test connection before and after the SMTP tests.
  - Expected: the receiving result is not changed by the SMTP tests.


## Linux and Android device acceptance

- [ ] **LIN-1** On Linux X11, launch standalone Mail and again through Broiler.Office. With a synthetic profile, edit a draft, close the window, and reopen to verify draft persistence. Exercise clipboard, file picking and external links. Record whether Secret Service is available. See the [Linux host guide](linux-host.md).
- [ ] **AND-1** On an Android device, use a synthetic profile. Open the compact folder drawer, read a saved message offline, reply, and rotate. Check focus, 48 dp targets, system bars, the password dialog title, the document picker, and external links. See the [Android guide](android.md).
