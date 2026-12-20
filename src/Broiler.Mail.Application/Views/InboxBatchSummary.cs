// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   9
// Annotated:        0/9
// Exempt:           16
// Human-reviewed:   0/9
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       9
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Application.ViewModels;
using Broiler.UI.Panel.Standard;
using Broiler.Graphics.Geometry;
using Broiler.UI.Menu;
using Broiler.Mail.Core.Messages;
using Broiler.UI;
using Broiler.UI.Button;
using Broiler.UI.Button.Standard;
using Broiler.UI.Forms;
using Broiler.UI.ComboBox;
using Broiler.UI.ComboBox.Standard;
using Broiler.UI.Forms.Standard;
using Broiler.UI.Standard;
using Broiler.UI.Label.Standard;
using Broiler.UI.Toolbar;
using Broiler.UI.Toolbar.Standard;

namespace Broiler.Mail.Application.Views;

internal sealed class InboxBatchSummary : UiElement
{
    private readonly StandardPanel _content = new() { Spacing = 10 };
    private readonly InboxViewModel _model;
    private readonly StandardLabel _heading = new() { TextStyle = StandardTextStyle.Title };
    private readonly InlineFeedback _status = new();
    private readonly StandardToolbar _actions = Toolbar();
    private readonly StandardToolbar _confirmation = Toolbar();
    private readonly StandardButton _delete, _cancel, _confirm, _keep;
    private readonly MailMenuButton _move;
    private readonly Dictionary<InboxBatchAction, StandardButton> _buttons = [];
    private IReadOnlyList<MailMessageKey> _selection = [];
    private MailMessageKey[]? _pendingDelete;
    private readonly StandardComboBox _moveDestination = new() { AccessibleName = "Batch destination", PreferredSize = new BSize(230, 34) };
    private readonly StandardToolbar _movePicker = Toolbar();
    private readonly StandardButton _applyMove;
    private string[] _mailboxes = [];

    internal InboxBatchSummary(InboxViewModel model, Action back)
    {
        _model = model;
        AddChild(_content);
        Back = Button("Back to messages", back);
        _content.AddChild(Back);
        _content.AddChild(_heading);
        _content.AddChild(_actions);
        _content.AddChild(_status);
        _content.AddChild(_confirmation);
        foreach (var (action, label) in new (InboxBatchAction, string)[]
        {
            (InboxBatchAction.MarkRead, "Mark read"), (InboxBatchAction.MarkUnread, "Mark unread"),
            (InboxBatchAction.Star, "Star"), (InboxBatchAction.Unstar, "Unstar"),
            (InboxBatchAction.Archive, "Archive"), (InboxBatchAction.Trash, "Move to Trash"),
        })
        {
            var button = Button(label, () => _model.StartBatch(action, _selection));
            _buttons.Add(action, button);
            _actions.AddChild(button);
        }

        _move = new MailMenuButton(MailToolbarButton.Labeled("Move to…"), () => _model.MoveDestinations
            .Select(folder => new UiMenuItem(folder.MailboxId, folder.MailboxId)
            { IsEnabled = _model.CanBatch(InboxBatchAction.Move, folder.MailboxId) }), "Move selected messages");
        _move.Invoked += id => _model.StartBatch(InboxBatchAction.Move, _selection, id);
        _movePicker.Visibility = UiVisibility.Collapsed;
        _applyMove = Button("Move messages", () =>
        {
            if (_moveDestination.SelectedIndex is var index && (uint)index < (uint)_mailboxes.Length)
                _model.StartBatch(InboxBatchAction.Move, _selection, _mailboxes[index]);
        });
        _applyMove.IsEnabled = false;
        _moveDestination.SelectionChanged += (_, _) => _applyMove.IsEnabled = _moveDestination.SelectedIndex >= 0;
        _movePicker.AddChild(_moveDestination);
        _movePicker.AddChild(_applyMove);
        _movePicker.AddChild(Button("Close folder picker", () =>
        {
            _movePicker.Visibility = UiVisibility.Collapsed;
            if (_move.Trigger.CanFocus) Session?.SetFocus(_move.Trigger);
        }));
        _content.AddChild(_movePicker);
        _actions.AddChild(_move);
        _delete = Button("Delete permanently…", ConfirmDeletion);
        _actions.AddChild(_delete);
        _keep = Button("Keep messages", () =>
        {
            _pendingDelete = null;
            Refresh(_selection, Back.Visibility == UiVisibility.Visible);
            Session?.SetFocus(_delete);
        });
        _confirm = Button("Delete permanently", () =>
        {
            var pending = _pendingDelete;
            _pendingDelete = null;
            if (pending is not null) _model.StartBatch(InboxBatchAction.Delete, pending);
        });
        _confirmation.AddChild(_keep);
        _confirmation.AddChild(_confirm);
        _cancel = Button("Cancel batch", _model.Cancel);
        _content.AddChild(_cancel);
    }

    protected override BSize MeasureCore(BSize availableSize) => _content.Measure(availableSize);
    protected override void ArrangeCore(BRect finalRect) => _content.Arrange(finalRect);

    internal StandardButton Back { get; }

    internal void OpenMovePicker()
    {
        _mailboxes = _model.MoveDestinations.Select(folder => folder.MailboxId)
            .Where(mailbox => _model.CanBatch(InboxBatchAction.Move, mailbox)).ToArray();
        if (_mailboxes.Length == 0) return;
        _moveDestination.SetItems(_mailboxes.Select(mailbox => new UiComboBoxItem(mailbox, mailbox)));
        _moveDestination.SelectedIndex = -1;
        _movePicker.Visibility = UiVisibility.Visible;
        if (_moveDestination.CanFocus) Session?.SetFocus(_moveDestination);
    }

    internal void ConfirmDeletion()
    {
        if (_selection.Count < 2 || !_model.CanBatch(InboxBatchAction.Delete)) return;
        _pendingDelete = _selection.ToArray();
        Refresh(_selection, Back.Visibility == UiVisibility.Visible);
        if (_keep.CanFocus) Session?.SetFocus(_keep);
    }

    internal void Refresh(IReadOnlyList<MailMessageKey> selection, bool compact)
    {
        if (!_selection.SequenceEqual(selection))
        {
            _pendingDelete = null;
            _movePicker.Visibility = UiVisibility.Collapsed;
        }
        if (_model.IsBatchRunning) _movePicker.Visibility = UiVisibility.Collapsed;
        _selection = selection;
        bool running = _model.IsBatchRunning;
        bool hadFocus = Session?.FocusedElement is { } focused && focused.IsDescendantOf(_content);
        bool confirming = _pendingDelete is not null && _model.CanBatch(InboxBatchAction.Delete);
        if (!confirming) _pendingDelete = null;
        Back.Visibility = compact ? UiVisibility.Visible : UiVisibility.Collapsed;
        _heading.Text = selection.Count > 1 ? $"{selection.Count} messages selected" : "Batch triage";
        _status.Set(confirming ? $"Permanently delete {selection.Count} messages from Trash? This cannot be undone." : _model.BatchStatus,
            confirming ? FeedbackKind.Warning : FeedbackKind.Information);
        _actions.Visibility = !running && !confirming && selection.Count > 1 ? UiVisibility.Visible : UiVisibility.Collapsed;
        _cancel.Visibility = running ? UiVisibility.Visible : UiVisibility.Collapsed;
        _confirmation.Visibility = confirming ? UiVisibility.Visible : UiVisibility.Collapsed;
        foreach (var (action, button) in _buttons) button.IsEnabled = _model.CanBatch(action);
        _move.Trigger.IsEnabled = _model.MoveDestinations.Any(folder => _model.CanBatch(InboxBatchAction.Move, folder.MailboxId));
        _delete.Visibility = _model.IsPermanentDeleteFolder ? UiVisibility.Visible : UiVisibility.Collapsed;
        _delete.IsEnabled = _model.CanBatch(InboxBatchAction.Delete);
        if (hadFocus && Session is { } session && (session.FocusedElement?.CanFocus != true || running))
        {
            if (running) session.SetFocus(_cancel);
            else if (Back.CanFocus) session.SetFocus(Back);
            else if (_buttons[InboxBatchAction.MarkRead].CanFocus) session.SetFocus(_buttons[InboxBatchAction.MarkRead]);
        }
    }

    private static StandardToolbar Toolbar() => new() { Overflow = UiToolbarOverflow.Wrap, Spacing = 6 };

    private static StandardButton Button(string text, Action clicked)
    {
        var button = new StandardButton { Text = text };
        button.Clicked += (_, _) => clicked();
        return button;
    }
}
