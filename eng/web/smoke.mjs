import assert from "node:assert/strict";
import { createServer } from "node:http";
import { createRequire } from "node:module";
import { mkdir, readFile, writeFile } from "node:fs/promises";
import { extname, resolve, sep } from "node:path";

const require = createRequire(import.meta.url);
const { chromium } = require(process.env.MAIL_PLAYWRIGHT_PATH || "playwright");
const root = resolve(process.argv[2] ?? "artifacts/mail-browser/wwwroot");
const output = resolve(process.argv[3] ?? "artifacts/mail-browser-tests");
const prefix = "/fixture/mail/";
const types = { ".html": "text/html", ".js": "text/javascript", ".css": "text/css",
    ".wasm": "application/wasm", ".json": "application/json" };

const server = createServer(async (request, response) => {
    try {
        const path = new URL(request.url, "http://localhost").pathname;
        if (!path.startsWith(prefix)) { response.writeHead(404).end(); return; }
        const file = resolve(root, decodeURIComponent(path.slice(prefix.length)) || "index.html");
        if (!file.startsWith(root + sep)) { response.writeHead(403).end(); return; }
        const bytes = await readFile(file);
        response.writeHead(200, { "Content-Type": types[extname(file)] ?? "application/octet-stream" }).end(bytes);
    } catch {
        response.writeHead(404).end();
    }
});

await mkdir(output, { recursive: true });
await new Promise((ok, reject) => server.once("error", reject).listen(0, "127.0.0.1", ok));
const origin = `http://127.0.0.1:${server.address().port}`;
let browser;
try {
    browser = await chromium.launch();
    const page = await browser.newPage({ viewport: { width: 1100, height: 760 }, colorScheme: "light" });
    const errors = [];
    page.on("pageerror", error => errors.push(error.message));
    page.on("console", message => { if (message.type() === "error") errors.push(message.text()); });
    page.on("response", response => { if (response.status() >= 400) errors.push(`${response.status()} ${response.url()}`); });
    await page.route("**/*", route => {
        const url = new URL(route.request().url());
        if (url.origin === origin && url.pathname.startsWith(prefix) && route.request().method() === "GET")
            return route.continue();
        errors.push(`Unexpected request: ${route.request().method()} ${url.href}`);
        return route.abort();
    });

    try {
        await page.goto(`${origin}${prefix}?smoke`);
        await page.waitForFunction(() => {
            const state = window.mailFixture?.snapshot();
            return state?.ready && state.messages === 4;
        }, undefined, { timeout: 15000 });
        const state = () => page.evaluate(() => window.mailFixture.snapshot());
        const canvas = page.locator("#mail-canvas");
        const initial = await state();
        assert.equal(initial.body, "");
        assert.equal(initial.view, "inbox");
        assert.equal(initial.canSend, false);

        async function capture(name) {
            await page.screenshot({ path: resolve(output, name) });
            assert.equal((await state()).cpuFallback, false, "The frame should use the browser Canvas renderer");
        }

        await page.waitForFunction(() => window.mailFixture.snapshot().firstVisibleRow.length > 0);
        assert.equal((await state()).firstPreview, "");
        await capture("inbox.png");

        await canvas.click({ position: (await state()).inboxFilter });
        await page.waitForFunction(() => document.activeElement?.id === "mail-text-input");
        await page.keyboard.insertText("Bring one screen");
        await page.waitForFunction(() => window.mailFixture.snapshot().filteredCount === 1);
        const filtered = await state();
        assert.match(filtered.firstVisibleRow, /Friday workshop/);
        assert.equal(filtered.firstPreview, "");
        assert.equal(filtered.body, "");
        await capture("inbox-search.png");
        await page.waitForFunction(() => window.mailFixture.snapshot().clearInboxFilter.x >= 0);
        await canvas.click({ position: (await state()).clearInboxFilter });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.filteredCount === 4 && state.clearInboxFilter.x < 0 && document.activeElement?.id === "mail-text-input";
        });

        await page.keyboard.press("Control+a");
        await page.keyboard.insertText("no such message");
        await page.waitForFunction(() => window.mailFixture.snapshot().filteredCount === 0);
        await capture("inbox-search-empty.png");

        await page.keyboard.press("Control+a");
        await page.keyboard.insertText("STUDIO NORTH");
        await page.waitForFunction(() => window.mailFixture.snapshot().filteredCount === 1);
        await page.keyboard.press("Enter");
        await page.waitForFunction(() => window.mailFixture.snapshot().body.startsWith("Bring one screen"));

        await canvas.click({ position: (await state()).inboxFilter });
        await page.waitForFunction(() => document.activeElement?.id === "mail-text-input");
        await page.keyboard.press("Escape");
        await page.waitForFunction(() => window.mailFixture.snapshot().filteredCount === 4);
        await canvas.click({ position: (await state()).firstRow });
        await page.waitForFunction(() => window.mailFixture.snapshot().body.startsWith("The review starts at eleven."));
        assert.equal((await state()).listVisible, true);
        await capture("opened-message.png");
        assert.equal((await state()).railInline, true);
        await capture("workspace-three-pane.png");
        await page.setViewportSize({ width: 800, height: 600 });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return !state.railInline && state.listVisible && state.folders.x >= 0;
        });
        await capture("workspace-two-pane.png");
        await canvas.click({ position: (await state()).folders });
        await page.waitForFunction(() => window.mailFixture.snapshot().drawerOpen);
        assert.equal((await state()).listVisible, true);
        await capture("workspace-two-pane-drawer.png");
        await page.keyboard.press("Escape");
        await page.waitForFunction(() => !window.mailFixture.snapshot().drawerOpen);
        await page.setViewportSize({ width: 1100, height: 760 });
        await page.waitForFunction(() => window.mailFixture.snapshot().railInline);

        await page.emulateMedia({ colorScheme: "dark" });
        await page.waitForFunction(() => window.mailFixture.snapshot().dark);
        await capture("opened-message-dark.png");
        await page.emulateMedia({ forcedColors: "active", colorScheme: "dark" });
        await page.waitForFunction(() => window.mailFixture.snapshot().highContrast);
        await capture("opened-message-high-contrast.png");
        await page.emulateMedia({ forcedColors: "none", colorScheme: "light" });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return !state.dark && !state.highContrast;
        });

        await page.setViewportSize({ width: 440, height: 760 });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return !state.listVisible && state.backButton.x >= 0;
        });
        await capture("opened-message-compact.png");

        // Back returns to the existing list. Reopening its selected row reuses the same message.
        await canvas.click({ position: (await state()).backButton });
        await page.waitForFunction(() => window.mailFixture.snapshot().listVisible);
        await capture("inbox-compact.png");
        await canvas.click({ position: (await state()).inboxFilter });
        await page.waitForFunction(() => document.activeElement?.id === "mail-text-input");
        await page.keyboard.insertText("design review");
        await page.waitForFunction(() => window.mailFixture.snapshot().filteredCount === 1);
        assert.equal((await state()).listVisible, true);
        await capture("inbox-search-compact.png");
        await page.keyboard.press("Escape");
        await page.waitForFunction(() => window.mailFixture.snapshot().filteredCount === 4);
        await canvas.click({ position: (await state()).firstRow });
        await page.waitForFunction(() => !window.mailFixture.snapshot().listVisible);
        await page.setViewportSize({ width: 1100, height: 760 });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.listVisible && state.replyButton.x > state.firstRow.x && state.backButton.x < 0;
        });

        await canvas.click({ position: (await state()).replyButton });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.inlineReply && state.draftEditorFocused && document.activeElement?.id === "mail-text-input";
        });
        const reply = await state();
        assert.equal(reply.view, "inbox");
        assert.ok(reply.originalTextHeight >= 48, "The original message text should be visible above the draft");
        assert.equal(reply.listVisible, true);
        assert.equal(reply.subject, "Re: December design review");
        assert.match(reply.to, /mira@example\.test/);
        assert.match(reply.draft, /The review starts at eleven\./);
        assert.equal(reply.canSend, false);

        const typed = "I’ll bring the draft. Grüße Ω";
        await page.keyboard.insertText(typed);
        await page.waitForFunction(text => window.mailFixture.snapshot().draft.includes(text), typed);
        await page.keyboard.press("Backspace");
        await page.waitForFunction(text => {
            const draft = window.mailFixture.snapshot().draft;
            return draft.includes(text.slice(0, -1)) && !draft.includes(text);
        }, typed);
        const edited = await state();
        assert.match(edited.draft, /The review starts at eleven\./);
        assert.equal(edited.canSend, false);
        const original = edited.body;
        assert.ok(edited.originalTextHeight >= 48);
        await capture("inline-reply-wide.png");

        await canvas.click({ position: (await state()).replyDetails });
        await page.waitForFunction(() => window.mailFixture.snapshot().focusedEditText.includes("mira@example.test"));
        await capture("inline-reply-details.png");
        await page.keyboard.press("Control+a");
        await page.keyboard.insertText("review@example.test");
        await page.waitForFunction(() => window.mailFixture.snapshot().to === "review@example.test");
        await canvas.click({ position: (await state()).replyDetails });
        await page.waitForFunction(() => window.mailFixture.snapshot().draftEditorFocused);
        assert.equal((await state()).draft, edited.draft);
        assert.equal((await state()).to, "review@example.test");
        assert.equal((await state()).body, original);
        await capture("inline-reply-recipient-edited.png");

        await page.setViewportSize({ width: 440, height: 760 });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return !state.listVisible && state.inlineReply && state.draftEditorFocused;
        });
        const compact = await state();
        assert.ok(compact.originalTextHeight >= 48, "The compact reply should keep original text visible");
        assert.equal(compact.body, original);
        assert.equal(compact.draft, edited.draft);
        await capture("inline-reply-compact.png");

        await page.setViewportSize({ width: 640, height: 480 });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return window.innerHeight === 480 && state.inlineReply && state.draftEditorFocused && state.originalTextHeight >= 32 && state.draftEditorHeight >= 28;
        });
        await capture("inline-reply-short.png");
        await page.setViewportSize({ width: 440, height: 760 });

        await page.keyboard.press("Escape");
        await page.waitForFunction(() => !window.mailFixture.snapshot().inlineReply);
        const closed = await state();
        assert.equal(closed.body, original);
        assert.equal(closed.draft, edited.draft);
        assert.equal(closed.listVisible, false);

        await page.keyboard.press("Control+r");
        await page.waitForFunction(() => window.mailFixture.snapshot().draftEditorFocused);
        const reopened = await state();
        assert.equal(reopened.inlineReply, true);
        assert.equal(reopened.draft, edited.draft);
        assert.equal(reopened.canSend, false);
        await page.keyboard.press("Escape");
        await page.waitForFunction(() => !window.mailFixture.snapshot().inlineReply);
        await canvas.click({ position: (await state()).folders });
        await page.waitForFunction(() => window.mailFixture.snapshot().drawerOpen);
        await capture("workspace-compact-folders.png");
        await canvas.click({ position: (await state()).folderRows.Projects });
        await page.waitForFunction(() => window.mailFixture.snapshot().folderRows.Studio.x >= 0);
        await canvas.click({ position: (await state()).folderRows.Studio });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return !state.drawerOpen && state.mailbox === "Projects/Studio" && state.messages === 1;
        });
        await canvas.click({ position: (await state()).connectionMode });
        await page.waitForFunction(() => window.mailFixture.snapshot().offline);
        await canvas.click({ position: (await state()).firstRow });
        await page.waitForFunction(() => window.mailFixture.snapshot().body.startsWith("The archived reference"));
        await capture("workspace-offline-folder.png");

        await page.setViewportSize({ width: 1100, height: 760 });
        await page.waitForFunction(() => window.mailFixture.snapshot().railInline);
        await canvas.click({ position: (await state()).folderRows.Outbox });
        await page.waitForFunction(() => window.mailFixture.snapshot().view === "outbox");
        assert.equal((await state()).modal, false);
        await capture("workspace-outbox.png");
        await page.keyboard.press("Control+7");
        await page.waitForFunction(() => window.mailFixture.snapshot().view === "unified" && window.mailFixture.snapshot().savedInboxCount === 4);
        assert.equal((await state()).modal, false);
        await capture("workspace-unified-saved-inbox.png");
        await canvas.click({ position: (await state()).unifiedFirst });
        await page.waitForFunction(() => window.mailFixture.snapshot().unifiedOpen.x >= 0);
        await canvas.click({ position: (await state()).unifiedOpen });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.view === "inbox" && state.mailbox === "INBOX" && state.body.startsWith("The review starts at eleven.");
        });
        await canvas.click({ position: (await state()).folderRows["Saved Originals"] });
        await page.waitForFunction(() => window.mailFixture.snapshot().view === "originals" && window.mailFixture.snapshot().savedOriginalCount === 1);
        assert.equal((await state()).modal, false);
        await capture("workspace-saved-originals.png");

        await page.keyboard.press("Control+1");
        await page.waitForFunction(() => window.mailFixture.snapshot().view === "inbox");
        await page.keyboard.press("Control+n");
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.composerOpen && !state.modal && state.draft === "" && state.draftActions["Switch back"].x >= 0;
        });
        await capture("previous-draft-parked.png");
        await canvas.click({ position: (await state()).draftActions["Switch back"] });
        await page.waitForFunction(text => window.mailFixture.snapshot().draft === text, edited.draft);
        await canvas.click({ position: (await state()).draftActions["Discard draft"] });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.draftActions["Keep draft"].x >= 0 && state.focusedButton === "Keep draft";
        });
        await capture("keep-first-discard.png");
        await page.keyboard.press("Escape");
        await page.waitForFunction(() => window.mailFixture.snapshot().draftActions["Keep draft"].x < 0);
        assert.equal((await state()).draft, edited.draft);
        await canvas.click({ position: (await state()).draftPicker.trigger });
        await page.waitForFunction(() => window.mailFixture.snapshot().firstSavedDraft === "(No subject)");
        assert.ok((await state()).draftPicker.Close.x >= 0);
        await capture("draft-picker-desktop.png");
        await canvas.click({ position: (await state()).draftPicker["Remove…"] });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.focusedButton === "Keep saved draft" && state.draftPicker["Keep saved draft"].x >= 0;
        });
        await capture("draft-picker-keep-saved.png");
        await canvas.click({ position: (await state()).draftPicker["Keep saved draft"] });
        await page.keyboard.press("Escape");
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.draftPicker.list.x < 0 && state.focusedButton === "Drafts (1) ▾";
        });
        assert.equal((await state()).draft, edited.draft);

        await page.setViewportSize({ width: 640, height: 480 });
        await page.waitForFunction(() => !window.mailFixture.snapshot().railInline);
        await page.keyboard.press("Enter");
        await page.waitForFunction(() => window.mailFixture.snapshot().draftPicker.list.x >= 0);
        await capture("draft-picker-compact.png");
        await page.keyboard.press("Tab");
        await page.waitForFunction(() => window.mailFixture.snapshot().focusedButton === "Resume");
        await page.keyboard.press("Shift+Tab");
        await page.keyboard.press("Enter");
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.composerOpen && !state.modal && state.draft === "" && state.draftPicker.list.x < 0;
        });
        await canvas.click({ position: (await state()).draftPicker.trigger });
        await page.waitForFunction(() => window.mailFixture.snapshot().firstSavedDraft === "Re: December design review");
        await capture("draft-picker-edited-reply.png");
        await canvas.click({ position: (await state()).draftPicker["Resume"] });
        await page.waitForFunction(text => window.mailFixture.snapshot().draft === text, edited.draft);
        assert.equal((await state()).canSend, false);
        await canvas.click({ position: (await state()).draftPicker.trigger });
        await page.waitForFunction(() => window.mailFixture.snapshot().draftPicker.list.x >= 0);
        await canvas.click({ position: { x: 3, y: 3 } });
        await page.waitForFunction(() => window.mailFixture.snapshot().draftPicker.list.x < 0);
        assert.equal((await state()).draft, edited.draft);
        await canvas.click({ position: (await state()).composerControls["Browse inbox"] });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return !state.composerOpen && state.view === "inbox" && state.hasDraft;
        });
        await capture("modeless-compact-inbox.png");
        await canvas.click({ position: (await state()).composerControls["Return to draft"] });
        await page.waitForFunction(() => window.mailFixture.snapshot().composerOpen);
        assert.equal((await state()).draft, edited.draft);

        await page.setViewportSize({ width: 1440, height: 520 });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.composerOpen && !state.modal && state.composerControls.messages.x >= 0;
        });
        assert.equal((await state()).view, "inbox");
        await page.waitForFunction(() => window.mailFixture.snapshot().composerControls.original.x >= 0);
        const readerPoint = (await state()).composerControls.original;
        const canvasBounds = await canvas.boundingBox();
        await page.mouse.move(canvasBounds.x + readerPoint.x, canvasBounds.y + readerPoint.y);
        await page.mouse.wheel(0, 390);
        await page.waitForFunction(() => window.mailFixture.snapshot().originalScroll > 0);
        assert.equal((await state()).composerOpen, true);

        await page.setViewportSize({ width: 1440, height: 900 });
        await page.waitForFunction(() => window.mailFixture.snapshot().inboxFilter.x >= 0);
        await canvas.click({ position: (await state()).inboxFilter });
        await page.waitForFunction(() => document.activeElement?.id === "mail-text-input");
        await page.keyboard.insertText("Friday workshop");
        await page.waitForFunction(() => window.mailFixture.snapshot().filteredCount === 1);
        await canvas.click({ position: (await state()).firstRow });
        await page.waitForFunction(() => window.mailFixture.snapshot().body.startsWith("Bring one screen"));
        assert.equal((await state()).composerOpen, true);
        assert.equal((await state()).draft, edited.draft);
        await capture("modeless-reading-another-message.png");

        await canvas.click({ position: (await state()).composerControls.original });
        await page.keyboard.press("Control+a");
        await page.keyboard.press("Control+c");
        await page.keyboard.press("Control+4");
        await page.waitForFunction(() => window.mailFixture.snapshot().draftEditorFocused);
        await page.waitForFunction(() => document.activeElement?.id === "mail-text-input");
        await page.keyboard.press("Control+End");
        await page.keyboard.press("Enter");
        await page.keyboard.press("Control+v");
        await page.waitForFunction(text => {
            const state = window.mailFixture.snapshot();
            return state.draft.startsWith(text) && state.draft.includes("Bring one screen");
        }, edited.draft);
        await capture("modeless-pasted-quote.png");

        await page.keyboard.press("Control+2");
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.view === "account" && state.modal && !!state.composerPause;
        });
        await page.keyboard.press("Escape");
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.view === "inbox" && !state.modal && !state.composerPause && state.composerOpen;
        });
        const draftBeforeClose = (await state()).draft;
        await canvas.click({ position: (await state()).composerControls.Close });
        await page.waitForFunction(() => !window.mailFixture.snapshot().composerOpen);
        await page.keyboard.press("Control+4");
        await page.waitForFunction(() => window.mailFixture.snapshot().composerOpen);
        assert.equal((await state()).draft, draftBeforeClose);
        await page.goto(`${origin}${prefix}?smoke`);
        await page.waitForFunction(() => window.mailFixture?.snapshot().messages === 4);
        await canvas.click({ position: (await state()).firstRow });
        await page.waitForFunction(() => window.mailFixture.snapshot().readerContacts["+ Save contact"].x >= 0);
        await capture("reader-save-contact.png");
        await canvas.click({ position: (await state()).readerContacts["+ Save contact"] });
        await page.waitForFunction(() => window.mailFixture.snapshot().readerContacts["Contact saved"].x >= 0);
        await capture("reader-contact-saved.png");

        await page.keyboard.press("Control+n");
        await page.waitForFunction(() => document.activeElement?.id === "mail-text-input");
        await page.keyboard.insertText('"Example, Existing" <existing@example.test>, Mir');
        await page.waitForFunction(() => window.mailFixture.snapshot().firstRecipientSuggestion === "Mira Klein <mira@example.test>");
        await capture("compose-recipient-autocomplete.png");
        await page.keyboard.press("Escape");
        await page.waitForFunction(() => window.mailFixture.snapshot().firstRecipientSuggestion === "");
        assert.equal((await state()).composerOpen, true);
        assert.equal((await state()).to, '"Example, Existing" <existing@example.test>, Mir');
        await page.keyboard.insertText("a");
        await page.waitForFunction(() => !!window.mailFixture.snapshot().firstRecipientSuggestion);
        await page.keyboard.press("ArrowDown");
        await page.keyboard.press("Enter");
        await page.waitForFunction(() => window.mailFixture.snapshot().to === '"Example, Existing" <existing@example.test>, "Mira Klein" <mira@example.test>, ');

        await page.keyboard.press("Tab");
        await page.waitForFunction(() => window.mailFixture.snapshot().focusedButton === "Show Cc and Bcc");
        await page.keyboard.press("Enter");
        const fill = async field => {
            await page.keyboard.press("Tab");
            await page.waitForFunction(() => document.activeElement?.id === "mail-text-input");
            await page.keyboard.insertText("mira@");
            await page.waitForFunction(() => !!window.mailFixture.snapshot().firstRecipientSuggestion);
            if (field === "Bcc") await capture("compose-bcc-autocomplete.png");
            await page.keyboard.press("Tab");
            await page.waitForFunction(name => window.mailFixture.snapshot()[name] === '"Mira Klein" <mira@example.test>, ', field.toLowerCase());
        };
        await fill("Cc");
        await fill("Bcc");
        assert.equal((await state()).canSend, false);

        await page.goto(`${origin}${prefix}?smoke=compose-send`);
        await page.waitForFunction(() => window.mailFixture?.snapshot().ready);
        await page.keyboard.press("Control+n");
        await page.waitForFunction(() => window.mailFixture.snapshot().composerOpen && window.mailFixture.snapshot().canSend);
        await page.waitForFunction(() => document.activeElement?.id === "mail-text-input");
        await page.keyboard.insertText("reader@example.test");
        await page.waitForFunction(() => window.mailFixture.snapshot().to === "reader@example.test");

        await canvas.click({ position: (await state()).senderPicker });
        await page.waitForFunction(() => window.mailFixture.snapshot().senderPickerOpen);
        await capture("compose-from-options.png");
        await page.keyboard.press("ArrowDown");
        await page.keyboard.press("Enter");
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return !state.senderPickerOpen && state.sender === "reader-alias@example.test" && state.draft.includes("-- \nDemo Reader Alias");
        });
        assert.equal((await state()).to, "reader@example.test");
        await capture("compose-from-alias.png");

        await canvas.click({ position: (await state()).draftActions.Send });
        await page.waitForFunction(() => window.mailFixture.snapshot().focusedButton === "Add subject");
        assert.equal((await state()).simulatedSubmissions, 0);
        await capture("compose-blank-subject-warning.png");
        await canvas.click({ position: (await state()).draftActions["Add subject"] });
        await page.waitForFunction(() => document.activeElement?.id === "mail-text-input");
        await page.keyboard.insertText("Draft subject");
        await page.waitForFunction(() => window.mailFixture.snapshot().subject === "Draft subject");
        assert.equal((await state()).simulatedSubmissions, 0);

        await page.keyboard.press("Control+a");
        await page.keyboard.press("Backspace");
        await page.waitForFunction(() => window.mailFixture.snapshot().subject === "");
        await canvas.click({ position: (await state()).draftActions.Send });
        await page.waitForFunction(() => window.mailFixture.snapshot().focusedButton === "Add subject");
        await canvas.click({ position: (await state()).draftActions["Send without subject"] });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.simulatedSubmissions === 1 && !state.canSend && !state.senderPickerEnabled;
        });
        assert.equal((await state()).sender, "reader-alias@example.test");
        await page.goto(`${origin}${prefix}?smoke=account-setup`);
        await page.waitForFunction(() => window.mailFixture?.snapshot().ready && window.mailFixture.snapshot().view === "account");
        const accountAction = async label => {
            await page.waitForFunction(name => window.mailFixture.snapshot().accountControls[name]?.x >= 0, label);
            await canvas.click({ position: (await state()).accountControls[label] });
        };
        const revealAccountControl = async label => {
            const area = await canvas.boundingBox();
            const x = area.x + area.width / 2 + 430;
            const y = area.y + area.height / 2;
            await page.mouse.move(x, y);
            await page.mouse.wheel(0, -1800);
            for (let attempt = 0; attempt < 18; attempt++) {
                await page.waitForTimeout(100);
                if ((await state()).accountControls[label]?.x >= 0) return;
                await page.mouse.wheel(0, 160);
            }
            throw new Error(`Account control is not visible: ${label}`);
        };
        const typeAccount = async (label, value) => {
            await revealAccountControl(label);
            await accountAction(label);
            await page.waitForFunction(() => document.activeElement?.id === "mail-text-input");
            await page.keyboard.press("Control+a");
            await page.keyboard.insertText(value);
        };
        const chooseAccount = async (label, key) => {
            await revealAccountControl(label);
            await accountAction(label);
            await page.keyboard.press(key);
            await page.keyboard.press("Enter");
        };
        await accountAction("Dismiss hints");
        await typeAccount("Display name", "Fixture Reader");
        await typeAccount("Email address", "setup@example.test");
        await typeAccount("IMAP server (hostname only)", "imap.example.test");
        await typeAccount("Username", "setup");
        await chooseAccount("Connection security", "ArrowDown");
        await page.waitForFunction(() => window.mailFixture.snapshot().account.imapPort === "143");
        await capture("account-smart-port.png");
        await typeAccount("IMAP port", "1993");
        await chooseAccount("Connection security", "ArrowUp");
        await page.waitForFunction(() => window.mailFixture.snapshot().account.imapPort === "1993");
        await typeAccount("Password / app password", "synthetic-imap-password");
        assert.equal((await state()).focusedEditText, "");
        await revealAccountControl("outgoing-tab");
        await accountAction("outgoing-tab");
        await chooseAccount("Outgoing mail setup", "ArrowDown");
        await chooseAccount("SMTP connection security", "ArrowUp");
        await page.waitForFunction(() => window.mailFixture.snapshot().account.smtpPort === "465");
        await typeAccount("SMTP server (hostname only)", "smtp.example.test");
        await typeAccount("SMTP username", "setup");
        await typeAccount("SMTP password / app password", "synthetic-smtp-password");
        assert.equal((await state()).focusedEditText, "");
        await accountAction("Save account");
        await page.waitForFunction(() => {
            const account = window.mailFixture.snapshot().account;
            return account.savedName === "Fixture Reader" && account.imapSaved === "yes" && account.smtpSaved === "yes";
        });
        await revealAccountControl("Test SMTP sign-in");
        await accountAction("Test SMTP sign-in");
        await page.waitForFunction(() => window.mailFixture.snapshot().account.smtpTest === "Passed");
        await accountAction("Test connection");
        await page.waitForFunction(() => window.mailFixture.snapshot().account.test === "Passed");
        await revealAccountControl("Display name");
        await capture("account-one-pass-tested.png");

        await typeAccount("Display name", "Unsaved name");
        await page.keyboard.press("Escape");
        await page.waitForFunction(() => window.mailFixture.snapshot().focusedButton === "Keep editing");
        await capture("account-unsaved-changes.png");
        await page.keyboard.press("Escape");
        await page.waitForFunction(() => window.mailFixture.snapshot().accountControls["Keep editing"].x < 0);
        assert.equal((await state()).account.name, "Unsaved name");
        await page.keyboard.press("Escape");
        await accountAction("Discard unsaved changes");
        await page.waitForFunction(() => window.mailFixture.snapshot().view === "inbox");
        assert.equal((await state()).account.name, "Fixture Reader");

        await page.keyboard.press("Control+2");
        await page.waitForFunction(() => window.mailFixture.snapshot().view === "account");
        await typeAccount("Display name", "Saved on close");
        await page.keyboard.press("Escape");
        await accountAction("Save changes");
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.view === "inbox" && state.account.savedName === "Saved on close";
        });
        await page.setViewportSize({ width: 1360, height: 900 });
        await page.goto(`${origin}${prefix}?smoke=offline-sync`);
        await page.waitForFunction(() => window.mailFixture?.snapshot().ready && window.mailFixture.snapshot().messages === 4);
        assert.doesNotMatch((await state()).firstVisibleRow, /Field notes/);
        await page.keyboard.press("Control+3");
        await page.waitForFunction(() => window.mailFixture.snapshot().view === "settings");
        const settingsClick = async label => {
            await page.waitForFunction(name => window.mailFixture.snapshot().settingsControls[name].x >= 0, label);
            await canvas.click({ position: (await state()).settingsControls[label] });
        };
        await settingsClick("storage-tab");
        const storageAction = async label => {
            await page.mouse.move(1131, 565);
            for (let attempt = 0; attempt < 12 && (await state()).storageControls[label].x < 0; attempt++) {
                await page.mouse.wheel(0, 235);
                await page.waitForTimeout(100);
            }
            await page.waitForFunction(name => window.mailFixture.snapshot().storageControls[name]?.x >= 0, label, { timeout: 5000 });
            await canvas.click({ position: (await state()).storageControls[label] });
        };
        await storageAction("Show local mail storage");
        await storageAction("Sync offline folders");
        await page.waitForFunction(() => window.mailFixture.snapshot().syncStatus.startsWith("Syncing INBOX"));
        await capture("offline-sync-progress.png");
        await storageAction("Cancel offline sync");
        await page.waitForFunction(() => window.mailFixture.snapshot().syncStatus.includes("sync canceled"));
        assert.equal((await state()).messages, 4);
        await capture("offline-sync-canceled.png");
        await page.keyboard.press("Control+Shift+Y");
        await page.waitForFunction(() => window.mailFixture.snapshot().syncStatus.includes("6 messages available offline"));
        await capture("offline-sync-complete.png");
        await page.keyboard.press("Escape");
        await page.waitForFunction(() => window.mailFixture.snapshot().view === "inbox");
        assert.match((await state()).firstVisibleRow, /Field notes for offline reading/);
        await canvas.click({ position: (await state()).connectionMode });
        await page.waitForFunction(() => window.mailFixture.snapshot().offline);
        await canvas.click({ position: (await state()).firstRow });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.fromCache && state.body.startsWith("This field report was downloaded");
        });
        await capture("offline-sync-read-inbox.png");
        await canvas.click({ position: (await state()).folderRows.Projects });
        await page.waitForFunction(() => window.mailFixture.snapshot().folderRows.Studio.x >= 0);
        await canvas.click({ position: (await state()).folderRows.Studio });
        await page.waitForFunction(() => window.mailFixture.snapshot().messages === 1 && window.mailFixture.snapshot().mailbox === "Projects/Studio");
        await canvas.click({ position: (await state()).firstRow });
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.offline && state.fromCache && state.body.startsWith("The archived reference");
        });
        await capture("offline-sync-read-studio.png");
        await canvas.click({ position: (await state()).connectionMode });
        await page.waitForFunction(() => !window.mailFixture.snapshot().offline);
        await page.mouse.click(22, 47);
        await capture("offline-sync-file-menu.png");
        await page.mouse.click(90, 231);
        await page.waitForFunction(() => window.mailFixture.snapshot().syncStatus.startsWith("Syncing"));
        await page.waitForFunction(() => window.mailFixture.snapshot().syncStatus.includes("6 messages available offline"));
        await page.goto(`${origin}${prefix}?smoke=storage-maintenance`);
        await page.waitForFunction(() => window.mailFixture?.snapshot().ready && window.mailFixture.snapshot().messages === 4);
        await page.keyboard.press("Control+3");
        await page.waitForFunction(() => window.mailFixture.snapshot().view === "settings");
        await settingsClick("storage-tab");
        await storageAction("Show local mail storage");
        await page.waitForFunction(() => window.mailFixture.snapshot().maintenance.usage.includes("6 downloaded bodies"));
        assert.equal((await state()).maintenance.backups, "2");
        await capture("storage-automatic-usage.png");

        await storageAction("Show saved backups");
        await page.mouse.move(1100, 620);
        await page.mouse.wheel(0, 240);
        await page.waitForFunction(() => window.mailFixture.snapshot().backupPicker.x >= 0);
        await canvas.click({ position: (await state()).backupPicker });
        await page.keyboard.press("ArrowDown");
        await page.keyboard.press("Enter");
        await storageAction("Delete selected backup…");
        await page.waitForFunction(() => window.mailFixture.snapshot().focusedButton === "Keep backup");
        await capture("storage-delete-confirmation.png");
        await page.keyboard.press("Enter");
        assert.equal((await state()).maintenance.backups, "2");
        await storageAction("Delete selected backup…");
        await storageAction("Delete backup permanently");
        await page.waitForFunction(() => window.mailFixture.snapshot().maintenance.backups === "1");

        await storageAction("Create verified backup");
        await page.waitForFunction(() => window.mailFixture.snapshot().maintenance.status.includes("not enough disk space"));
        assert.equal((await state()).messages, 4);
        await page.mouse.move(1131, 565);
        await page.mouse.wheel(0, -1800);
        await page.waitForTimeout(120);
        await storageAction("Clear cache without backup (disk full)");
        await page.waitForFunction(() => window.mailFixture.snapshot().focusedButton === "Keep cache");
        await capture("storage-disk-full-first-confirmation.png");
        await storageAction("Continue without backup…");
        await page.waitForFunction(() => window.mailFixture.snapshot().maintenance.stage === "2");
        assert.equal((await state()).messages, 4);
        await capture("storage-disk-full-final-confirmation.png");
        await storageAction("Clear cache permanently");
        await page.waitForFunction(() => {
            const state = window.mailFixture.snapshot();
            return state.maintenance.usage.includes("0 downloaded bodies") && state.messages === 0;
        });
        await page.mouse.move(1131, 565);
        await page.mouse.wheel(0, -1400);
        await page.waitForTimeout(150);
        await capture("storage-cache-cleared.png");
        await page.setViewportSize({ width: 1100, height: 760 });
        await page.goto(`${origin}${prefix}?smoke=batch-triage`);
        await page.waitForFunction(() => window.mailFixture?.snapshot().messages === 4);
        const waitBatch = (test, argument) => page.waitForFunction(test, argument);
        async function batchButton(name) {
            await waitBatch(label => window.mailFixture.snapshot().batch.buttons[label].x > 0, name);
            const { x, y } = (await state()).batch.buttons[name];
            await canvas.click({ position: { x, y } });
        }
        async function selectRow(index, modifiers = []) {
            const { firstRow, batch } = await state();
            await canvas.click({ position: { x: firstRow.x, y: firstRow.y + index * batch.rowHeight }, modifiers });
        }
        await selectRow(0);
        await selectRow(2, ["Control"]);
        await waitBatch(() => window.mailFixture.snapshot().batch.count === 2);
        await capture("batch-selection-wide.png");
        await selectRow(0);
        await page.keyboard.press("Shift+ArrowDown");
        await waitBatch(() => window.mailFixture.snapshot().batch.count === 2);
        await selectRow(3, ["Shift"]);
        await waitBatch(() => window.mailFixture.snapshot().batch.count === 4);
        await selectRow(0);
        await page.keyboard.press("Control+a");
        await waitBatch(() => window.mailFixture.snapshot().batch.count === 4);
        await batchButton("Mark read");
        await waitBatch(() => window.mailFixture.snapshot().batch.status.startsWith("Updating message"));
        await capture("batch-progress.png");
        await waitBatch(() => window.mailFixture.snapshot().batch.status === "Completed 4 of 4 messages.");
        assert.equal((await state()).batch.read, 4);
        await batchButton("Mark unread");
        await waitBatch(() => window.mailFixture.snapshot().batch.status.startsWith("Stopped after 1 of 4."));
        assert.equal((await state()).batch.read, 3);
        await capture("batch-partial-stop.png");
        await batchButton("Star");
        await batchButton("Cancel batch");
        await waitBatch(() => window.mailFixture.snapshot().batch.status.startsWith("Canceled after 0 of 4."));
        assert.equal((await state()).batch.starred, 0);
        await capture("batch-canceled.png");

        await page.setViewportSize({ width: 640, height: 600 });
        await batchButton("Back to messages");
        await batchButton("Review selected messages");
        await waitBatch(() => window.mailFixture.snapshot().batch.buttons["Mark read"].x > 0);
        await capture("batch-selection-compact.png");

        await page.setViewportSize({ width: 1100, height: 760 });
        await waitBatch(() => window.mailFixture.snapshot().batch.buttons["Move to Trash"].x > 0);
        await batchButton("Move to Trash");
        await waitBatch(() => window.mailFixture.snapshot().messages === 0 &&
            window.mailFixture.snapshot().batch.status === "Completed 4 of 4 messages.");
        await canvas.click({ position: (await state()).folderRows.Trash });
        await waitBatch(() => window.mailFixture.snapshot().messages === 4);
        await selectRow(0);
        await page.keyboard.press("Control+a");
        await batchButton("Delete permanently…");
        await waitBatch(() => window.mailFixture.snapshot().batch.buttons["Keep messages"].x > 0);
        await capture("batch-delete-confirmation.png");
        await batchButton("Keep messages");
        assert.equal((await state()).messages, 4);
        await batchButton("Delete permanently…");
        await batchButton("Delete permanently");
        await waitBatch(() => window.mailFixture.snapshot().messages === 0 &&
            window.mailFixture.snapshot().batch.status === "Completed 4 of 4 messages.");
        await capture("batch-delete-complete.png");

        await page.goto(`${origin}${prefix}?smoke=batch-triage`);
        await page.waitForFunction(() => window.mailFixture?.snapshot().messages === 4);
        const menu = name => page.waitForFunction(label => window.mailFixture.snapshot().contextMenu === label, name);
        const restored = name => page.waitForFunction(label => {
            const state = window.mailFixture.snapshot();
            return !state.contextMenu && state.contextFocus === label;
        }, name);
        await canvas.click({ position: (await state()).firstRow, button: "right" });
        await menu("Message context menu");
        await capture("context-message-right-click.png");
        await page.keyboard.press("Escape");
        await restored("Messages");
        await page.keyboard.press("Shift+F10");
        await menu("Message context menu");
        await page.keyboard.press("Escape");
        await restored("Messages");
        await selectRow(1, ["Control"]);
        await page.keyboard.press("ContextMenu");
        await menu("Message context menu");
        assert.equal((await state()).batch.count, 2);
        await capture("context-messages-keyboard.png");
        await page.keyboard.press("Enter");
        await restored("Messages");
        await page.waitForFunction(() => window.mailFixture.snapshot().batch.read === 4);
        await canvas.click({ position: (await state()).folderRows.Archive, button: "right" });
        await menu("Folder context menu");
        assert.equal((await state()).messages, 4);
        await capture("context-folder-right-click.png");
        await page.keyboard.press("Escape");
        await restored("Mail folders");
        await page.keyboard.press("Shift+F10");
        await menu("Folder context menu");
        await capture("context-folder-keyboard.png");
        await page.keyboard.press("Enter");
        await page.waitForFunction(() => window.mailFixture.snapshot().messages === 1);

        await page.goto(`${origin}${prefix}?smoke=batch-triage`);
        await page.waitForFunction(() => window.mailFixture?.snapshot().messages === 4);
        await selectRow(0);
        await page.keyboard.press("f");
        await page.waitForFunction(() => window.mailFixture.snapshot().selectedSubject === "Friday workshop");
        assert.equal((await state()).batch.starred, 0);
        await capture("shortcuts-type-ahead.png");
        await page.keyboard.press("F1");
        await page.waitForFunction(() => window.mailFixture.snapshot().view === "settings");
        await capture("shortcuts-help.png");

        await page.keyboard.press("Escape");
        await page.keyboard.press("Control+3");
        await settingsClick("reading-tab");
        await capture("shortcuts-reading-settings.png");
        await settingsClick("Single-key mail triage shortcuts");
        await page.keyboard.press("ArrowDown");
        await page.keyboard.press("Enter");
        await settingsClick("Mark messages as read");
        await page.keyboard.press("ArrowDown");
        await page.keyboard.press("Enter");
        await settingsClick("Save settings");
        await page.waitForFunction(() => window.mailFixture.snapshot().singleKeyTriage);
        await page.keyboard.press("Escape");
        await selectRow(0);
        await page.waitForFunction(() => window.mailFixture.snapshot().batch.read === 3);
        await page.keyboard.press("s");
        await page.waitForFunction(() => window.mailFixture.snapshot().batch.starred === 1);
        await capture("shortcuts-triage-active.png");

        await canvas.click({ position: (await state()).inboxFilter });
        await page.waitForFunction(() => document.activeElement?.id === "mail-text-input");
        await page.keyboard.type("esuraf");
        await page.waitForFunction(() => window.mailFixture.snapshot().focusedEditText === "esuraf");
        await page.keyboard.press("Control+Shift+g");
        await page.keyboard.press("Control+q");
        assert.equal((await state()).batch.starred, 1);
        assert.equal((await state()).messages, 4);
        await capture("shortcuts-search-isolation.png");
        await page.keyboard.press("Escape");
        await page.keyboard.press("Control+n");
        await page.waitForFunction(() => window.mailFixture.snapshot().composerOpen);
        const editor = (await state()).composerControls.editor;
        await canvas.click({ position: editor });
        await page.waitForFunction(() => document.activeElement?.id === "mail-text-input");
        await page.keyboard.type("esuraf");
        await page.waitForFunction(() => window.mailFixture.snapshot().draft.includes("esuraf"));
        await page.keyboard.press("Control+Shift+g");
        await page.keyboard.press("Control+q");
        assert.equal((await state()).batch.starred, 1);
        assert.equal((await state()).messages, 4);
        await capture("shortcuts-draft-isolation.png");

        const polishShots = [];
        for (const [width, height] of [[640, 480], [1100, 720], [1920, 1080]]) {
            for (const text of [100, 200]) {
                const gallery = await browser.newPage({ viewport: { width: Math.max(width, 1100), height: Math.max(height, 760) }, deviceScaleFactor: 1.25 });
                try {
                    await gallery.route("**/*", route => {
                        const url = new URL(route.request().url());
                        if (url.origin === origin && url.pathname.startsWith(prefix) && route.request().method() === "GET")
                            return route.continue();
                        errors.push(`Unexpected gallery request: ${url.href}`);
                        return route.abort();
                    });
                    await gallery.goto(`${origin}${prefix}?smoke=batch-triage&text=${text}`);
                    await gallery.waitForFunction(() => window.mailFixture?.snapshot().ready && window.mailFixture.snapshot().messages === 4);
                    const galleryCanvas = gallery.locator("#mail-canvas");
                    const first = await gallery.evaluate(() => window.mailFixture.snapshot().firstRow);
                    await galleryCanvas.click({ position: first });
                    await gallery.waitForFunction(() => window.mailFixture.snapshot().body.startsWith("The review starts"));
                    await galleryCanvas.press("Control+Shift+g");
                    await gallery.waitForFunction(() => window.mailFixture.snapshot().batch.starred === 1);
                    // Open the compact reader before resizing so very large type may use the whole single pane.
                    if (width < 680) await gallery.keyboard.press("Enter");
                    await gallery.setViewportSize({ width, height });
                    if (width < 680) await gallery.waitForFunction(() => !window.mailFixture.snapshot().listVisible);
                    await gallery.evaluate(() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve))));
                    const shot = `polish-${width}x${height}-text-${text}.png`;
                    await gallery.screenshot({ path: resolve(output, shot) });
                    assert.equal(await gallery.evaluate(() => window.mailFixture.snapshot().cpuFallback), false);
                    polishShots.push(shot);
                } finally {
                    await gallery.close();
                }
            }
        }

        assert.deepEqual(errors, []);
        const result = { browser: browser.version(), openedMessage: true, replied: true,
            editedDraft: true, inboxPreviews: true, loadedMessageSearch: true, clearInboxFilter: true, originalVisible: true, inlineReplyResumed: true, replyDetailsEdited: true, shortViewport: true, darkReader: true, highContrastReader: true,
            compactRoundTrip: true, responsiveFolders: true, offlineFolderRead: true, inlineOutbox: true, inlineUnifiedInbox: true, owningInboxJump: true, inlineSavedOriginals: true, draftParkedAndRestored: true, keepFirstDiscard: true, compactDraftPicker: true, draftPickerKeyboardResume: true, modelessBrowseAndPaste: true, modelessReaderScroll: true, accountPause: true, draftReopenedAfterClose: true, defaultFixtureSendDisabled: true, draftSenderChanged: true, blankSubjectConfirmed: true, readerContactSaved: true, recipientAutocompleteToCcBcc: true, autocompleteEscapeIsolated: true, onePassAccountSetup: true, bothFixtureSignInsPassed: true, smartPortDefaults: true, dirtyAccountClose: true, storageAutomaticUsage: true, storageBackupDeletion: true, diskFullDoubleConfirmation: true, offlineSyncCompleted: true, offlineSyncFileMenu: true, offlineSyncCanceledAndRetried: true, syncedFoldersReadableOffline: true, simulatedSubmissions: 1, canvasRendering: true, batchPointerAndKeyboardSelection: true, batchMarkRead: true, batchStoppedAfterUncertainResult: true, batchCanceled: true, compactBatchSummary: true, batchTrashAndConfirmedDelete: true, messageContextMenu: true, batchContextMenu: true, folderContextMenu: true, contextFocusRestored: true, triageTypeAheadOff: true, triageSingleKeyOn: true, triageReadDwell: true, triageEditIsolation: true, triageRichEditIsolation: true, polishShots, galleryDeviceScale: 1.25, networkErrors: errors };
        await writeFile(resolve(output, "results.json"), JSON.stringify(result, null, 2) + "\n");
        console.log(JSON.stringify(result));
    } catch (error) {
        await page.screenshot({ path: resolve(output, "failure.png") });
        console.error(errors);
        throw error;
    }
} finally {
    await browser?.close();
    await new Promise(ok => server.close(ok));
}
