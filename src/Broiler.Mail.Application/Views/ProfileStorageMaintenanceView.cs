// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        0/3
// Exempt:           0
// Human-reviewed:   0/3
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       3
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Core.Services;
using Broiler.UI;
using Broiler.UI.Button;
using Broiler.UI.Button.Standard;
using Broiler.UI.ComboBox;
using Broiler.UI.ComboBox.Standard;
using Broiler.UI.Forms;
using Broiler.UI.Forms.Standard;
using Broiler.UI.Panel.Standard;
using Broiler.UI.Toolbar;
using Broiler.UI.Toolbar.Standard;

namespace Broiler.Mail.Application.Views;

internal sealed class ProfileStorageMaintenanceView(ProfileStorageViewModel model)
{
    internal UiElement CreateContent()
    {
        var panel = new StandardPanel { Spacing = 8 };
        var backups = new FormSection("Saved backups", "Exported .eml files and attachments stay where you saved them.",
            collapsible: true, expanded: false) { ShowText = "Show saved backups", HideText = "Hide saved backups" };
        var count = ConfigurationForm.AddText(backups.Content, "");
        var picker = new StandardComboBox { AccessibleName = "Saved profile backup" };
        var delete = new StandardButton { Text = "Delete selected backup…" };
        backups.Content.AddChild(picker);
        backups.Content.AddChild(delete);
        var deletePrompt = new StandardPanel { Spacing = 8 };
        var selected = ConfigurationForm.AddText(deletePrompt, "");
        var keepBackup = new StandardButton { Text = "Keep backup" };
        var confirmDelete = new StandardButton { Text = "Delete backup permanently" };
        deletePrompt.AddChild(Actions(keepBackup, confirmDelete));
        backups.Content.AddChild(deletePrompt);
        panel.AddChild(backups);

        var recovery = new FormSection("Emergency recovery", "Use this option when you cannot create a recovery backup.",
            collapsible: true, expanded: false) { ShowText = "Show emergency recovery", HideText = "Hide emergency recovery" };
        var emergency = new StandardButton { Text = "Clear cache without backup (disk full)" };
        recovery.Content.AddChild(emergency);
        var emergencyPrompt = new StandardPanel { Spacing = 8 };
        var warning = ConfigurationForm.AddText(emergencyPrompt, "");
        var keepCache = new StandardButton { Text = "Keep cache" };
        var proceed = new StandardButton { Text = "Continue without backup…" };
        var confirmClear = new StandardButton { Text = "Clear cache permanently" };
        emergencyPrompt.AddChild(Actions(keepCache, proceed, confirmClear));
        recovery.Content.AddChild(emergencyPrompt);
        panel.AddChild(recovery);
        var feedback = new InlineFeedback();
        panel.AddChild(feedback);
        IReadOnlyList<ProfileBackupInfo>? shown = null;
        bool updating = false, offered = false;

        void Focus(StandardButton button)
        {
            if (panel.Session is not { } session || !button.CanFocus) return;
            session.RenderFrame();
            session.SetFocus(button);
            button.BringIntoView();
        }

        void Refresh()
        {
            if (panel.IsDisposed) return;
            updating = true;
            if (!ReferenceEquals(shown, model.Backups))
            {
                shown = model.Backups;
                picker.SetItems(shown.Select(row => new UiComboBoxItem(row.Name, $"{row.Name} · {row.Bytes / 1048576d:0.0} MiB")));
            }
            picker.SelectedIndex = model.Backups.ToList().IndexOf(model.SelectedBackup!);
            updating = false;
            count.Text = model.Backups.Count == 1 ? "1 backup in this profile’s backups folder."
                : $"{model.Backups.Count} backups in this profile’s backups folder.";
            bool deleting = model.PendingBackupDeletion is not null;
            bool confirming = model.EmergencyConfirmation != 0;
            picker.IsEnabled = !model.IsBusy && !deleting && !confirming && model.Backups.Count > 0;
            delete.IsEnabled = picker.IsEnabled && model.SelectedBackup is not null;
            deletePrompt.Visibility = deleting ? UiVisibility.Visible : UiVisibility.Collapsed;
            selected.Text = model.PendingBackupDeletion is { } row ? $"Permanently delete {row.Name}?" : "";
            if (model.OfferEmergencyRecovery && !offered) recovery.IsExpanded = true;
            offered = model.OfferEmergencyRecovery;
            emergency.IsEnabled = !model.IsBusy && !deleting && !confirming;
            emergencyPrompt.Visibility = confirming ? UiVisibility.Visible : UiVisibility.Collapsed;
            warning.Text = model.EmergencyConfirmation == 1
                ? "Clear all downloaded headers and message bodies? Mail stored only in this cache will be lost."
                : "Confirm permanent cache clearing without a backup. Accounts, settings, drafts, saved passwords, exports and server mail are kept.";
            proceed.Visibility = model.EmergencyConfirmation == 1 ? UiVisibility.Visible : UiVisibility.Collapsed;
            confirmClear.Visibility = model.EmergencyConfirmation == 2 ? UiVisibility.Visible : UiVisibility.Collapsed;
            if (!confirming && panel.Session?.FocusedElement == keepCache) Focus(emergency);
            if (!deleting && panel.Session?.FocusedElement == keepBackup) Focus(delete);
            if (model.OfferEmergencyRecovery)
                feedback.Set(model.IsError ? model.Status : "A verified backup could not fit. Delete an old backup or use emergency recovery.", FeedbackKind.Warning);
            else feedback.Set(model.Status.StartsWith("Deleted backup", StringComparison.Ordinal) ||
                model.Status.StartsWith("Downloaded mail cache cleared", StringComparison.Ordinal) ? model.Status : "", FeedbackKind.Information);
        }

        picker.SelectionChanged += (_, _) => { if (!updating) model.SelectBackup(picker.SelectedIndex); };
        delete.Clicked += (_, _) => { model.RequestBackupDeletion(); Focus(keepBackup); };
        keepBackup.Clicked += (_, _) => { model.CancelMaintenanceConfirmation(); Focus(delete); };
        confirmDelete.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            Focus(backups.Toggle!);
            await model.DeleteSelectedBackupAsync();
        });
        emergency.Clicked += (_, _) => { model.RequestEmergencyClear(); Focus(keepCache); };
        keepCache.Clicked += (_, _) => { model.CancelMaintenanceConfirmation(); Focus(emergency); };
        proceed.Clicked += (_, _) => { model.ContinueEmergencyClear(); Focus(keepCache); };
        confirmClear.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            Focus(recovery.Toggle!);
            await model.ClearCacheWithoutBackupAsync();
        });
        backups.Toggle!.Clicked += (_, _) => { if (!backups.IsExpanded) model.CancelMaintenanceConfirmation(); };
        recovery.Toggle!.Clicked += (_, _) => { if (!recovery.IsExpanded) model.CancelMaintenanceConfirmation(); };
        model.Changed += (_, _) => Refresh();
        Refresh();
        return panel;
    }

    private static StandardToolbar Actions(params StandardButton[] buttons)
    {
        var toolbar = new StandardToolbar { Overflow = UiToolbarOverflow.Wrap, Spacing = 8 };
        foreach (var button in buttons) toolbar.AddChild(button);
        return toolbar;
    }
}
