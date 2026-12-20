import { dotnet } from "./_framework/dotnet.js";

const canvas = document.querySelector("#mail-canvas");
const input = document.querySelector("#mail-text-input");
const status = document.querySelector("#mail-status");
const dark = matchMedia("(prefers-color-scheme: dark)");
const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
const forcedColors = matchMedia("(forced-colors: active)");
let mail;
let frame = 0;
let ready = false;
let composing = false;
let compositionEcho = null;

function fail(message) {
    ready = false;
    status.hidden = false;
    status.textContent = "Could not start the Mail fixture.";
    console.error(message);
}

function scheduleFrame() {
    if (!ready || frame) return;
    frame = requestAnimationFrame(() => {
        frame = 0;
        try {
            mail.Resize(canvas.parentElement.clientWidth, canvas.parentElement.clientHeight, devicePixelRatio);
            mail.Render();
            status.hidden = true;
        } catch (error) {
            fail(error);
        }
    });
}

function appearance() {
    const textScale = new URLSearchParams(location.search).get("text") === "200" ? 2 : 1;
    mail.Appearance(dark.matches, reducedMotion.matches, forcedColors.matches, textScale);
    scheduleFrame();
}

function publishCaret(active, x, y) {
    input.style.left = `${x}px`;
    input.style.top = `${y}px`;
    if (active && document.activeElement === canvas) input.focus({ preventScroll: true });
    if (!active && document.activeElement === input) canvas.focus({ preventScroll: true });
}

function pointer(event, kind) {
    const bounds = canvas.getBoundingClientRect();
    mail.Pointer(kind, event.clientX - bounds.left, event.clientY - bounds.top,
        event.buttons, event.button, modifiersFor(event), event.timeStamp);
}

function keyCode(event) {
    if (/^Key[A-Z]$/.test(event.code)) return event.code.charCodeAt(3);
    if (/^Digit[0-9]$/.test(event.code)) return event.code.charCodeAt(5);
    return event.key === "ContextMenu" ? 0x5D : event.keyCode;
}

function modifiersFor(event) {
    return (event.shiftKey ? 1 : 0) | (event.ctrlKey ? 2 : 0)
        | (event.altKey ? 4 : 0) | (event.metaKey ? 8 : 0)
        | (event.getModifierState("AltGraph") ? 1024 : 0);
}

function key(event, down) {
    if (composing || event.isComposing || event.key === "Process") return;
    const code = keyCode(event);
    const modifiers = modifiersFor(event);
    const navigation = ["Tab", "Enter", "Escape", "F1", "F5", "F10", "ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight",
        "Home", "End", "PageUp", "PageDown", "Backspace", "Delete", "ContextMenu"];
    if (navigation.includes(event.key) || (event.ctrlKey && !event.altKey && ("1234567anrfkecvqgsu".includes(event.key.toLowerCase()) || event.shiftKey && code === 89)))
        event.preventDefault();
    mail.Key(event.key, code, down, modifiers, event.repeat, event.timeStamp);
}

function attachInput() {
    canvas.addEventListener("pointerdown", event => {
        canvas.focus({ preventScroll: true });
        canvas.setPointerCapture(event.pointerId);
        pointer(event, "down");
    });
    canvas.addEventListener("pointermove", event => pointer(event, "move"));
    canvas.addEventListener("pointerup", event => pointer(event, "up"));
    canvas.addEventListener("pointercancel", event => mail.CancelPointer(event.timeStamp));
    canvas.addEventListener("lostpointercapture", event => {
        if (event.buttons !== 0) mail.CancelPointer(event.timeStamp);
    });
    window.addEventListener("blur", event => mail.CancelPointer(event.timeStamp));
    canvas.addEventListener("wheel", event => {
        event.preventDefault();
        const bounds = canvas.getBoundingClientRect();
        const unitsPerNotch = [100, 3, 1][event.deltaMode] ?? 100;
        mail.Wheel(event.clientX - bounds.left, event.clientY - bounds.top, -event.deltaY / unitsPerNotch, false, event.timeStamp);
        mail.Wheel(event.clientX - bounds.left, event.clientY - bounds.top, -event.deltaX / unitsPerNotch, true, event.timeStamp);
    }, { passive: false });
    for (const target of [canvas, input]) {
        target.addEventListener("keydown", event => key(event, true));
        target.addEventListener("keyup", event => key(event, false));
        target.addEventListener("contextmenu", event => event.preventDefault());
    }
    input.addEventListener("compositionstart", () => { composing = true; });
    input.addEventListener("compositionend", event => {
        composing = false;
        if (event.data) {
            mail.Text(event.data, event.timeStamp);
            compositionEcho = event.data;
            setTimeout(() => { compositionEcho = null; }, 0);
        }
        input.value = "";
    });
    input.addEventListener("beforeinput", event => {
        if (composing || event.isComposing || event.inputType === "insertCompositionText") return;
        if (event.inputType === "insertText" && event.data) {
            event.preventDefault();
            if (event.data !== compositionEcho) mail.Text(event.data, event.timeStamp);
            compositionEcho = null;
        }
    });
    input.addEventListener("input", () => { if (!composing) input.value = ""; });
    input.addEventListener("paste", event => {
        event.preventDefault();
        if (event.isTrusted && event.clipboardData) mail.Text(event.clipboardData.getData("text/plain"), event.timeStamp);
    });
    new ResizeObserver(scheduleFrame).observe(canvas.parentElement);
    window.addEventListener("resize", scheduleFrame);
    for (const query of [dark, reducedMotion, forcedColors]) query.addEventListener("change", appearance);
}

function start() {
    attachInput();
    ready = true;
    appearance();
    canvas.focus({ preventScroll: true });
}

try {
    const { setModuleImports, getAssemblyExports, runMain } = await dotnet.create();
    setModuleImports("mail-host", {
        scheduleFrame, publishCaret, ready: start, failed: fail,
        batchTriage: () => new URL(location.href).searchParams.get("smoke") === "batch-triage",
        storageMaintenance: () => new URL(location.href).searchParams.get("smoke") === "storage-maintenance",
        offlineSync: () => new URL(location.href).searchParams.get("smoke") === "offline-sync",
        accountSetup: () => new URL(location.href).searchParams.get("smoke") === "account-setup",
        simulateSubmission: () => new URL(location.href).searchParams.get("smoke") === "compose-send",
        assetUrl: name => new URL(name, import.meta.url).href,
    });
    mail = (await getAssemblyExports("Broiler.Mail.WebAssembly")).Broiler.Mail.WebAssembly.BrowserMail;
    // Same-origin observers used by the fixture smoke test. These cannot drive Mail commands.
    if (new URL(location.href).searchParams.has("smoke")) {
        window.mailFixture = Object.freeze({
            snapshot: () => ({
                ready: ready && status.hidden, messages: mail.MessageCount(), body: mail.OpenBody(),
                view: mail.ActiveView(), subject: mail.DraftSubject(), to: mail.DraftTo(),
                originalScroll: mail.OriginalScrollOffset(), composerOpen: mail.ComposerOpen(), hasDraft: mail.ComposerHasDraft(), composerPause: mail.ComposerPause(),
                account: Object.fromEntries(["name", "imapPort", "smtpPort", "imapSaved", "smtpSaved", "savedName", "test", "smtpTest"].map(key =>
                    [key, mail.AccountState(key)])),
                accountControls: Object.fromEntries(["incoming-tab", "outgoing-tab", "Display name", "Email address", "IMAP server (hostname only)", "IMAP port",
                    "Connection security", "Outgoing mail setup", "Dismiss hints", "Username", "Password / app password", "SMTP server (hostname only)", "SMTP port", "SMTP username",
                    "SMTP connection security", "SMTP password / app password", "Save account", "Test connection", "Test SMTP sign-in", "Keep editing",
                    "Save changes", "Discard unsaved changes"].map(label =>
                    [label, { x: mail.AccountControl(label, false), y: mail.AccountControl(label, true) }])),
                syncStatus: mail.OfflineSyncStatus(), fromCache: mail.IsBodyFromCache(),
                maintenance: Object.fromEntries(["usage", "status", "backups", "stage", "pendingDelete"].map(key => [key, mail.StorageState(key)])),
                backupPicker: { x: mail.ActiveComboCoordinate("Saved profile backup", false), y: mail.ActiveComboCoordinate("Saved profile backup", true) },
                storageControls: Object.fromEntries(["Show local mail storage", "Sync offline folders", "Cancel offline sync",
                    "Show saved backups", "Delete selected backup…", "Keep backup", "Delete backup permanently",
                    "Create verified backup", "Clear cache without backup (disk full)", "Keep cache", "Continue without backup…", "Clear cache permanently"].map(label =>
                    [label, { x: mail.ActiveButtonCoordinate(label, false), y: mail.ActiveButtonCoordinate(label, true) }])),
                composerControls: Object.fromEntries(["editor", "original", "messages", "Browse inbox", "Return to draft", "Close"].map(label =>
                    [label, { x: mail.ComposerControl(label, false), y: mail.ComposerControl(label, true) }])),
                draftPicker: Object.fromEntries(["trigger", "list", "Resume", "Remove…", "Keep saved draft", "Save draft", "Close"].map(label =>
                    [label, { x: mail.DraftPickerCoordinate(label, false), y: mail.DraftPickerCoordinate(label, true) }])),
                firstSavedDraft: mail.FirstSavedDraftSubject(),
                draftActions: Object.fromEntries(["Switch back", "Discard draft", "Keep draft", "Discard permanently", "Send", "Add subject", "Send without subject", "Show Cc and Bcc"].map(label =>
                    [label, { x: mail.DraftActionCoordinate(label, false), y: mail.DraftActionCoordinate(label, true) }])),
                sender: mail.DraftSender(), senderPickerOpen: mail.SenderPickerOpen(), senderPickerEnabled: mail.SenderPickerEnabled(),
                senderPicker: { x: mail.SenderPickerCoordinate(false), y: mail.SenderPickerCoordinate(true) },
                draftFields: Object.fromEntries(["To", "Cc", "Bcc", "Subject"].map(label =>
                    [label, { x: mail.DraftFieldCoordinate(label, false), y: mail.DraftFieldCoordinate(label, true) }])),
                simulatedSubmissions: mail.SimulatedSubmissions(),
                cc: mail.DraftCc(), bcc: mail.DraftBcc(), firstRecipientSuggestion: mail.FirstRecipientSuggestion(),
                readerContacts: Object.fromEntries(["+ Save contact", "Contact saved"].map(label =>
                    [label, { x: mail.ReaderContactCoordinate(label, false), y: mail.ReaderContactCoordinate(label, true) }])),
                draft: mail.DraftText(), canSend: mail.CanSend(), cpuFallback: mail.UsedCpuFallback(),
                inlineReply: mail.InlineReplyOpen(), originalTextHeight: mail.OriginalTextHeight(),
                draftEditorFocused: mail.DraftEditorFocused(), draftEditorHeight: mail.DraftEditorHeight(),
                replyDetails: { x: mail.ReplyDetailsCoordinate(false), y: mail.ReplyDetailsCoordinate(true) },
                focusedEditText: mail.FocusedEditText(), focusedButton: mail.FocusedButton(),
                firstRow: { x: mail.FirstRowX(), y: mail.FirstRowY() },
                mailbox: mail.SelectedMailbox(), railInline: mail.RailInline(), drawerOpen: mail.NavigationDrawerOpen(),
                offline: mail.WorkOffline(), modal: mail.ModalOpen(), savedInboxCount: mail.SavedInboxCount(), savedOriginalCount: mail.SavedOriginalCount(),
                unifiedFirst: { x: mail.UnifiedCoordinate(false, false), y: mail.UnifiedCoordinate(false, true) },
                unifiedOpen: { x: mail.UnifiedCoordinate(true, false), y: mail.UnifiedCoordinate(true, true) },
                folders: { x: mail.WorkspaceButtonCoordinate(false, false), y: mail.WorkspaceButtonCoordinate(false, true) },
                connectionMode: { x: mail.WorkspaceButtonCoordinate(true, false), y: mail.WorkspaceButtonCoordinate(true, true) },
                folderRows: Object.fromEntries(["Inbox", "Projects", "Studio", "Outbox", "Archive", "Trash", "Saved Originals"].map(label =>
                    [label, { x: mail.FolderCoordinate(label, false), y: mail.FolderCoordinate(label, true) }])),
                singleKeyTriage: mail.SingleKeyTriage(), selectedSubject: mail.SelectedSubject(),
                settingsControls: Object.fromEntries(["reading-tab", "storage-tab", "keyboard-tab", "Save settings",
                    "Single-key mail triage shortcuts", "Mark messages as read"].map(label =>
                    [label, { x: mail.SettingsControl(label, false), y: mail.SettingsControl(label, true) }])),
                contextMenu: mail.ContextMenuName(), contextFocus: mail.FocusedContextOwner(),
                batch: { count: mail.SelectedRows(), rowHeight: mail.MessageRowHeight(), read: mail.ReadRows(),
                    starred: mail.StarredRows(), status: mail.BatchStatus(),
                    buttons: Object.fromEntries(["Receive mail", "Review selected messages", "Back to messages", "Mark read", "Mark unread", "Star",
                        "Archive", "Cancel batch", "Move to Trash", "Delete permanently…", "Keep messages", "Delete permanently"].map(label =>
                        [label, { x: mail.BatchButton(label, false), y: mail.BatchButton(label, true) }])) },
                filteredCount: mail.FilteredMessageCount(), firstVisibleRow: mail.FirstVisibleRow(), firstPreview: mail.FirstRowPreview(),
                inboxFilter: { x: mail.InboxFilterX(), y: mail.InboxFilterY() },
                clearInboxFilter: { x: mail.ClearInboxFilterCoordinate(false), y: mail.ClearInboxFilterCoordinate(true) },
                dark: mail.IsDark(), highContrast: mail.IsHighContrast(), listVisible: mail.ListVisible(),
                replyButton: { x: mail.ReaderButtonCoordinate(false, false), y: mail.ReaderButtonCoordinate(false, true) },
                backButton: { x: mail.ReaderButtonCoordinate(true, false), y: mail.ReaderButtonCoordinate(true, true) },
            }),
        });
    }
    runMain().catch(fail);
} catch (error) {
    fail(error);
}
