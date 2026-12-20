// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           2
// Human-reviewed:   0/2
// IP risk:          Low
// Security risk:    Medium
// Criteria:         2/0
// Resource impact:  2/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.UI.Forms.Standard;
using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Core.Settings;
using Broiler.UI;
using Broiler.UI.Button;
using Broiler.UI.Button.Standard;
using Broiler.UI.ComboBox;
using Broiler.UI.ComboBox.Standard;
using Broiler.UI.Label;
using Broiler.UI.Label.Standard;
using Broiler.UI.Standard;
using Broiler.UI.Panel.Standard;
using Broiler.UI.TabView.Standard;

namespace Broiler.Mail.Application.Views;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=CEAFC5
// Hairs-Falsified-If: choosing a theme in the list saves a different AppTheme, because the list order no longer matches the enum
// Hairs-Human:        PENDING
public sealed class SettingsView(SettingsViewModel model, IMailFilePicker? files = null, InboxViewModel? inbox = null, ICompactTouchMailHost? touchHost = null)
{
    /// <summary>Chooses files for this view; an unavailable picker when none was given, so views keep their typed paths.</summary>
    internal IMailFilePicker Files { get; } = files ?? UnavailableMailFilePicker.NotOnThisDeviceYet;

    internal Action? SelectShortcuts { get; private set; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=3445BE
    // Hairs-Falsified-If: choosing a theme in the list saves a different AppTheme, because the list order no longer matches the enum
    // Hairs-Human:        PENDING
    public UiElement CreateContent()
    {
        var panel = new StandardPanel { Spacing = 20 };
        var tabs = new StandardTabView { AccessibleName = "Settings sections" };
        panel.AddChild(tabs);
        var general = new StandardPanel { Spacing = 16 };
        var reading = new StandardPanel { Spacing = 16 };
        var storageTab = new StandardPanel { Spacing = 16 };
        var keyboard = new StandardPanel { Spacing = 16 };
        tabs.AddTab("general", "General & Appearance", general);
        tabs.AddTab("reading", "Reading & Composing", reading);
        tabs.AddTab("storage", "Storage, Offline & Backups", storageTab);
        tabs.AddTab("keyboard", "Keyboard Shortcuts", keyboard);
        var appearance = ConfigurationForm.AddSection(general, "Appearance", "Saved appearance and inbox spacing apply immediately. The system high-contrast mode takes precedence.");
        var theme = new StandardComboBox();
        theme.SetItems([new UiComboBoxItem("System", "Use system theme"), new UiComboBoxItem("Light", "Light"), new UiComboBoxItem("Dark", "Dark")]);
        theme.SelectedIndex = (int)model.Theme;
        ConfigurationForm.AddLabeledControl(appearance, "Theme", theme);
        var density = new StandardComboBox();
        density.SetItems([new UiComboBoxItem("Comfortable", "Comfortable"), new UiComboBoxItem("Compact", "Compact")]);
        density.SelectedIndex = (int)model.InboxDensity;
        ConfigurationForm.AddLabeledControl(appearance, "Inbox row spacing", density);
        if (model.Storage is not null || inbox?.SupportsOfflineFolders == true)
        {
            var section = new FormSection("Local mail storage", model.Storage is null ? "" : "Offline mail, backups and recovery.", collapsible: true, expanded: false)
                { ShowText = "Show local mail storage", HideText = "Hide local mail storage" };
            if (inbox?.SupportsOfflineFolders == true) section.Content.AddChild(OfflineFolderSyncView.Create(inbox, collapsible: false));
            if (model.Storage is { } storage)
            {
                section.Content.AddChild(new ProfileStorageView(storage, Files).CreateContent());
                section.Toggle!.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
                {
                    if (section.IsExpanded) await storage.RefreshAsync();
                    else storage.CancelMaintenanceConfirmation();
                });
            }
            storageTab.AddChild(section);
        }
        var window = touchHost is null ? ConfigurationForm.AddSection(general, "Window size", "Broiler.Mail reopens at its last size and position. A size saved here is used at the next start instead.") : new StandardPanel();
        var width = ConfigurationForm.AddField(window, "Initial window width (640–7680)", model.WindowWidth);
        var height = ConfigurationForm.AddField(window, "Initial window height (480–4320)", model.WindowHeight);
        var readingOptions = ConfigurationForm.AddSection(reading, "Reading");
        var format = Choice(readingOptions, "Preferred message format", "HTML when available", "Plain text", model.Settings.PreferPlainText);
        var markRead = Choice(readingOptions, "Mark messages as read", "Manual only", "After viewing for 2 seconds", model.Settings.MarkReadAfterViewing);
        var composing = ConfigurationForm.AddSection(reading, "Composing");
        var triage = Choice(readingOptions, "Single-key mail triage shortcuts",
            "Off — keep list type-ahead", "On — enable E, S, U, R, A, F in the list and reader", model.Settings.SingleKeyTriage);

        static StandardComboBox Choice(StandardPanel section, string label, string first, string second, bool alternate)
        {
            var control = new StandardComboBox { AccessibleName = label };
            control.SetItems([new("first", first), new("second", second)]);
            control.SelectedIndex = alternate ? 1 : 0;
            ConfigurationForm.AddLabeledControl(section, label, control);
            return control;
        }
        var blankSubject = new StandardComboBox { AccessibleName = "Blank subject warning" };
        blankSubject.SetItems([new UiComboBoxItem("warn", "Ask before sending"), new UiComboBoxItem("allow", "Send without asking")]);
        blankSubject.SelectedIndex = model.WarnOnBlankSubject ? 0 : 1;
        ConfigurationForm.AddLabeledControl(composing, "Blank subject warning", blankSubject);
        // Listed from the same table the key handling uses; collapsed so the settings stay short.
        var shortcuts = new FormSection("Keyboard shortcuts", "", collapsible: true, expanded: false)
        {
            // In sentence case, as every other command; composed from the title it would read "Show Keyboard shortcuts".
            ShowText = "Show keyboard shortcuts", HideText = "Hide keyboard shortcuts",
        };
        // Named for the toggle that controls it, and apart from the section's own name, as the composer's Cc and Bcc fields are.
        shortcuts.Content.AccessibleName = "Keyboard shortcut list";
        keyboard.AddChild(shortcuts);
        if (touchHost is not null)
        {
            void UpdateKeyboard() { if (!shortcuts.IsDisposed) shortcuts.Visibility = touchHost.HasHardwareKeyboard ? UiVisibility.Visible : UiVisibility.Collapsed; }
            touchHost.HardwareKeyboardChanged += (_, _) => UpdateKeyboard();
            UpdateKeyboard();
        }
        foreach (var shortcut in MailShortcuts.All)
            shortcuts.Content.AddChild(new StandardLabel
            {
                Text = $"{shortcut.Gesture}: {shortcut.Description}", UseMnemonic = false,
                Wrapping = UiTextWrapping.Wrap,
            });
        shortcuts.Content.AddChild(new StandardLabel
        {
            Text = "HTML reader: Ctrl+= / Ctrl+Plus and Ctrl+- zoom; Ctrl+0 resets. Ctrl+wheel zooms over the HTML body. Tab reaches links; Enter opens the focused link. Space / Shift+Space pages the focused HTML document.",
            UseMnemonic = false, Wrapping = UiTextWrapping.Wrap,
        });
        var save = new StandardButton { Text = "Save settings", IsDefault = true };
        var status = new InlineFeedback();
        var surface = ConfigurationForm.NameFeedback(new FormSurface(panel, FormSurface.ActionBar(save), status));

        void RefreshState()
        {
            if (panel.IsDisposed)
                return;
            bool canSave = model.CanSave && model.Storage?.IsSnapshotBusy != true;
            theme.IsEnabled = density.IsEnabled = blankSubject.IsEnabled = canSave;
            format.IsEnabled = markRead.IsEnabled = triage.IsEnabled = canSave;
            width.IsEnabled = height.IsEnabled = save.IsEnabled = canSave;
        }
        model.Changed += (_, _) => RefreshState();
        if (model.Storage is { } storageState) storageState.Changed += (_, _) => RefreshState();
        ConfigurationForm.BindFeedback(model, surface, status, new Dictionary<string, Broiler.UI.Edit.Standard.StandardEdit>
        { ["WindowWidth"] = width, ["WindowHeight"] = height });
        save.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            model.Theme = (AppTheme)theme.SelectedIndex;
            model.InboxDensity = (InboxDensity)density.SelectedIndex;
            model.WarnOnBlankSubject = blankSubject.SelectedIndex == 0;
            model.PreferPlainText = format.SelectedIndex == 1;
            model.MarkReadAfterViewing = markRead.SelectedIndex == 1;
            model.SingleKeyTriage = triage.SelectedIndex == 1;
            model.WindowWidth = width.Text;
            model.WindowHeight = height.Text;
            await model.SaveAsync();
        });
        SelectShortcuts = () =>
        {
            tabs.SelectedIndex = 3;
            if (!shortcuts.IsExpanded) shortcuts.Toggle?.Click();
        };
        RefreshState();
        return surface;
    }
}
