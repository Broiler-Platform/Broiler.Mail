// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   12
// Annotated:        0/12
// Exempt:           4
// Human-reviewed:   0/12
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       12
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Graphics.Geometry;
using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Core.Messages;
using Broiler.UI;
using Broiler.UI.Button;
using Broiler.UI.Button.Standard;
using Broiler.UI.Dialog.Standard;
using Broiler.UI.Forms.Standard;
using Broiler.UI.Label;
using Broiler.UI.Label.Standard;
using Broiler.UI.ListView;
using Broiler.UI.ListView.Standard;
using Broiler.UI.Panel;
using Broiler.UI.Panel.Standard;
using Broiler.UI.Standard;
using Broiler.UI.Window;

namespace Broiler.Mail.Application.Views;

/// <summary>A bounded, scrollable draft picker that leaves the composer layout in place.</summary>
internal sealed class SavedDraftsView : UiElement, IUiExpandable
{
    internal const string ListName = "Saved drafts for selected account";

    private readonly ComposerViewModel _model;
    private readonly StandardButton _trigger = new();
    internal StandardDialog? Popup { get; private set; }
    public bool IsExpanded => Popup is { IsPresented: true };
    public bool Expand() => Open();
    public bool Collapse() => IsExpanded && Popup!.Cancel();

    protected override BSize MeasureCore(BSize available)
    {
        _trigger.Measure(available);
        return _trigger.DesiredSize;
    }

    protected override void ArrangeCore(BRect bounds)
    {
        _trigger.Arrange(new BRect(bounds.Left, bounds.Top, Math.Min(_trigger.DesiredSize.Width, bounds.Width), bounds.Height));
        if (Popup?.Owner is { } owner) Popup.SetPlacement(Placement(owner));
    }

    internal SavedDraftsView(ComposerViewModel model)
    {
        _model = model;
        AddChild(_trigger);
        _trigger.Discloses = this;
        _trigger.Clicked += (_, _) => Open();
        _model.Changed += OnModelChanged;
        OnModelChanged(null, EventArgs.Empty);
    }

    private void OnModelChanged(object? sender, EventArgs args)
    {
        int count = _model.SavedDrafts.Count;
        _trigger.Text = $"Drafts ({count}) ▾";
        _trigger.AccessibleName = $"Saved drafts ({count})";
        _trigger.IsEnabled = _model.CanManageSavedDrafts;
    }

    private bool Open()
    {
        if (Popup is not null || !_trigger.CanFocus || !_model.CanManageSavedDrafts || Session is not { } session) return false;
        UiElement? parent = Parent;
        while (parent is not null && parent is not UiWindow) parent = parent.Parent;
        if (parent is not UiWindow owner) return false;

        var popup = new StandardDialog { Title = "Saved drafts", Chrome = UiWindowChrome.None, BreakOutMode = UiWindowBreakOutMode.Manual };
        var layout = new StandardPanel { LayoutMode = UiPanelLayoutMode.Dock, Spacing = 8 };
        var title = new StandardLabel { Text = "Saved drafts", TextStyle = StandardTextStyle.Subtitle };
        var summary = new StandardLabel { Wrapping = UiTextWrapping.Wrap, UseMnemonic = false, Role = StandardLabelRole.Muted };
        var picker = new StandardListView { AccessibleName = ListName, ItemPresenter = StandardTwoLineListItemPresenter.Instance };
        var resume = new StandardButton { Text = "Resume", AccessibleName = "Resume saved draft" };
        var remove = new StandardButton { Text = "Remove…" };
        var park = new StandardButton { Text = "Save draft", AccessibleName = "Save current to Drafts" };
        var close = new StandardButton { Text = "Close", AccessibleName = "Close draft picker" };
        var actions = FormSurface.ActionBar(resume, remove, park, close);
        var confirmation = new StandardPanel { Spacing = 4, AccessibleName = "Confirm removal of saved draft" };
        var warning = ConfigurationForm.AddText(confirmation, "");
        warning.UseMnemonic = false;
        var keep = new StandardButton { Text = "Keep saved draft" };
        var confirm = new StandardButton { Text = "Remove permanently" };
        confirmation.AddChild(FormSurface.ActionBar(keep, confirm));
        layout.AddChild(title); layout.SetDock(title, UiDock.Top);
        layout.AddChild(summary); layout.SetDock(summary, UiDock.Top);
        layout.AddChild(actions); layout.SetDock(actions, UiDock.Bottom);
        layout.AddChild(confirmation); layout.SetDock(confirmation, UiDock.Bottom);
        layout.AddChild(picker);
        popup.AddChild(new MeasuredContent(layout, measureLimit: () =>
            new BSize(Math.Max(0, popup.Placement.Width - popup.Padding * 2),
                Math.Max(0, popup.Placement.Height - popup.Padding * 2))));

        DraftSnapshot[] shown = [];
        Guid? Selected() => Guid.TryParse(picker.SelectedItemId, out var id) ? id : null;
        void Refresh()
        {
            var rows = _model.SavedDrafts.ToArray();
            if (!shown.SequenceEqual(rows))
            {
                shown = rows;
                picker.SetItems(rows.Select(DraftRow));
            }
            summary.Text = rows.Length == 0 ? "No saved drafts for this account." :
                _model.HasDraft ? "Resuming saves the draft you have open." : "Choose a draft to resume.";
            if (_model.SavedDraftLibraryCount >= 20)
                summary.Text += " The draft library is full.";
            var pending = Array.Find(shown, row => row.Draft.Id == _model.SavedDraftRemoval);
            confirmation.Visibility = pending is null ? UiVisibility.Collapsed : UiVisibility.Visible;
            warning.Text = pending is null ? "" : $"Permanently remove “{DraftRow(pending).Text}” from this device?";
            bool available = _model.CanManageSavedDrafts && pending is null;
            picker.Focusable = available && shown.Length > 0;
            resume.IsEnabled = remove.IsEnabled = available && Selected() is not null;
            park.IsEnabled = available && _model.CanParkDraft;
            keep.IsEnabled = confirm.IsEnabled = pending is not null && _model.CanManageSavedDrafts;
        }
        void ModelChanged(object? sender, EventArgs args) => Refresh();
        async Task ResumeAsync(Guid id)
        {
            if (!resume.IsEnabled) return;
            popup.Cancel();
            await _model.ResumeDraftAsync(id);
        }

        picker.SelectionChanged += (_, _) => Refresh();
        picker.ItemActivated += UiAsync.Handler<UiListItemEventArgs>(async (_, e) =>
        {
            if (Guid.TryParse(e.Item.Id, out var id)) await ResumeAsync(id);
        });
        resume.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            if (Selected() is { } id) await ResumeAsync(id);
        });
        park.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            popup.Cancel();
            await _model.ParkDraftAsync();
        });
        remove.Clicked += (_, _) =>
        {
            if (Selected() is { } id && _model.RequestSavedDraftRemoval(id)) session.SetFocus(keep);
        };
        keep.Clicked += (_, _) =>
        {
            _model.KeepSavedDraft();
            session.SetFocus(remove);
        };
        confirm.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) =>
        {
            session.SetFocus(close);
            if (await _model.ConfirmSavedDraftRemovalAsync() && !popup.IsDisposed && picker.CanFocus)
                session.SetFocus(picker);
        });
        close.Clicked += (_, _) => popup.Cancel();
        popup.Closed += (_, _) =>
        {
            _model.Changed -= ModelChanged;
            Popup = null;
            _trigger.Controls = null;
            _trigger.Invalidate(UiInvalidationKind.Semantic);
            if (_model.SavedDraftRemoval is not null) _model.KeepSavedDraft();
        };

        _model.Changed += ModelChanged;
        Refresh();
        if (picker.Items.Count > 0) picker.SelectedItemId = picker.Items[0].Id;
        session.SetFocus(_trigger);
        Popup = popup;
        _ = popup.ShowModal(owner, Placement(owner));
        StandardThemeController.ApplyToSubtree(popup, StandardControlPaint.GetTheme(_trigger));
        _trigger.Controls = popup;
        _trigger.Invalidate(UiInvalidationKind.Semantic);
        session.RenderFrame();
        session.SetFocus(picker.CanFocus ? picker : park.CanFocus ? park : close);
        return true;
    }

    private BRect Placement(UiWindow owner)
    {
        const double margin = 8;
        var area = owner.Bounds;
        var anchor = _trigger.GetVisibleBounds();
        double width = Math.Min(460, Math.Max(1, area.Width - margin * 2));
        double height = Math.Min(280, Math.Max(1, area.Height - margin * 2));
        double left = Math.Clamp(anchor.Left - area.Left, margin, Math.Max(margin, area.Width - width - margin));
        double top = Math.Clamp(anchor.Bottom - area.Top + 4, margin, Math.Max(margin, area.Height - height - margin));
        return new BRect(left, top, width, height);
    }

    private static UiListItem DraftRow(DraftSnapshot row)
    {
        string subject = new(row.Draft.Subject.Select(c => char.IsControl(c) ? ' ' : c).Take(100).ToArray());
        string status = row.State switch
        {
            DraftSubmissionState.Editing => "Draft",
            DraftSubmissionState.Sending => "Delivery unknown (interrupted)",
            DraftSubmissionState.Unknown => "Delivery unknown",
            _ => row.State.ToString(),
        };
        if (row.SentCopy != SentCopyState.NotRequested)
            status += row.SentCopy == SentCopyState.Pending ? " · Sent copy interrupted" : $" · Sent copy: {row.SentCopy}";
        return new UiListItem(row.Draft.Id.ToString(), string.IsNullOrWhiteSpace(subject) ? "(No subject)" : subject, status);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _model.Changed -= OnModelChanged;
            if (Popup is { IsDisposed: false, IsClosed: false } popup) popup.Cancel();
        }
        base.Dispose(disposing);
    }
}
