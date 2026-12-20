// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        0/2
// Exempt:           0
// Human-reviewed:   0/2
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Application.ViewModels;
using Broiler.UI;
using Broiler.UI.Button;
using Broiler.UI.Button.Standard;
using Broiler.UI.Forms;
using Broiler.UI.Forms.Standard;
using Broiler.UI.Standard;
using Broiler.UI.Toolbar;
using Broiler.UI.Toolbar.Standard;

namespace Broiler.Mail.Application.Views;

internal static class OfflineFolderSyncView
{
    internal static FormSection Create(InboxViewModel model, bool collapsible = true)
    {
        var section = new FormSection("Offline folders", "Save headers and message bodies for offline reading. Each sync checks up to 50 messages per selected folder.",
            collapsible: collapsible, expanded: !collapsible)
            { ShowText = "Show offline folders", HideText = "Hide offline folders" };
        var actions = new StandardToolbar { Overflow = UiToolbarOverflow.Wrap, Padding = 6, Spacing = 8 };
        var sync = new StandardButton { Text = "Sync offline folders", ToolTipText = MailShortcuts.For(MailCommand.SyncOfflineFolders).Gesture };
        var cancel = new StandardButton { Text = "Cancel offline sync" };
        var toggle = new StandardButton();
        var reload = new StandardButton { Text = "Reload folder selection" };
        foreach (var button in new[] { sync, cancel, toggle, reload }) actions.AddChild(button);
        section.Content.AccessibleName = "Offline folder sync controls";
        section.Content.AddChild(actions);
        var selection = new InlineFeedback();
        var feedback = new InlineFeedback();
        section.Content.AddChild(selection);
        section.Content.AddChild(feedback);

        sync.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) => await model.SyncOfflineFoldersAsync());
        cancel.Clicked += (_, _) => model.Cancel();
        toggle.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) => await model.ToggleOfflineFolderAsync());
        reload.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) => await model.ReloadOfflineFolderSelectionAsync());

        void Refresh()
        {
            if (section.IsDisposed) return;
            sync.IsEnabled = model.CanSyncOfflineFolders;
            cancel.Visibility = model.IsSyncingOfflineFolders ? UiVisibility.Visible : UiVisibility.Collapsed;
            toggle.Text = model.IsSelectedFolderOffline ? "Remove current folder from sync" : "Add current folder to sync";
            toggle.IsEnabled = model.CanToggleOfflineFolder;
            reload.Visibility = !model.OfflineFoldersReady ? UiVisibility.Visible : UiVisibility.Collapsed;
            reload.IsEnabled = model.CanSwitchFolder && !model.IsBusy && !model.IsSavingOfflineFolders;
            selection.Set(model.OfflineFoldersReady
                ? model.OfflineFolders.Count == 0 ? "Add folders to sync from this account."
                    : $"{model.OfflineFolders.Count}/8 folders selected · {string.Join(", ", model.OfflineFolders)}"
                : model.OfflineFolderSelectionError is null ? "Loading offline folder selection…" : "Could not load folder selection. Use Reload folder selection.",
                model.OfflineFoldersReady || model.OfflineFolderSelectionError is null ? FeedbackKind.Information : FeedbackKind.Error);
            feedback.Set(model.IsSavingOfflineFolders ? "Saving folder selection…" :
                model.OfflineFoldersReady && model.OfflineFolderSelectionError is not null ? "Could not save folder selection. Try again." :
                model.ProblemIsOfflineSync ? model.OfflineSyncStatus ?? model.ListProblem?.Text ?? "" :
                model.IsWorkOffline ? "Go online to sync offline folders." : model.OfflineSyncStatus ?? "",
                (model.OfflineFoldersReady && model.OfflineFolderSelectionError is not null) || (model.ProblemIsOfflineSync && model.ListProblem?.IsCancellation != true) ? FeedbackKind.Error : FeedbackKind.Information);
            if (section.Session is { } session)
            {
                if (session.FocusedElement == sync && cancel.CanFocus) session.SetFocus(cancel);
                else if (session.FocusedElement == cancel && sync.CanFocus) session.SetFocus(sync);
            }
        }

        model.Changed += (_, _) => Refresh();
        Refresh();
        return section;
    }
}
