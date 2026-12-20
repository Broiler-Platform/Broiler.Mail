// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   20
// Annotated:        0/20
// Exempt:           11
// Human-reviewed:   0/20
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       20
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Graphics.Geometry;
using Broiler.Input.Keyboard;
using Broiler.Input.Mouse;
using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.UI;
using Broiler.UI.Edit.Standard;
using Broiler.UI.Forms.Standard;
using Broiler.UI.ListView;
using Broiler.UI.ListView.Standard;

namespace Broiler.Mail.Application.Views;

/// <summary>A suggestions list rendered over the form, with the text field retaining keyboard focus.</summary>
internal sealed class RecipientAutocomplete : UiElement
{
    private readonly FormField _row;
    private readonly StandardEdit _field;
    private readonly ComposerViewModel _composer;
    private readonly RecipientBookViewModel _book;
    private readonly StandardListView _list = new()
    {
        AccessibleName = "Contact suggestions",
        ItemPresenter = StandardTwoLineListItemPresenter.Instance,
        Focusable = false,
        IsTabStop = false,
        Visibility = UiVisibility.Collapsed,
    };
    private SavedRecipient[] _matches = [];
    private (int Start, string Prefix)? _query;
    private string? _dismissedText;
    private UiSession? _attachedSession;
    private BRect _pressedPopup;

    internal RecipientAutocomplete(FormField row, ComposerViewModel composer)
    {
        _row = row;
        _field = (StandardEdit)row.Control;
        _composer = composer;
        _book = composer.RecipientBook!;
        AddChild(row);
        AddChild(_list);
        _field.Controls = _list;
        _field.TextChanged += FieldChanged;
        composer.Changed += ComposerChanged;
        _field.ToolTipText = "Type a saved contact’s name or email. Use the arrow keys and Enter or Tab to choose.";
    }

    internal IReadOnlyList<SavedRecipient> Matches => IsOpen ? _matches : [];
    private bool IsOpen => _matches.Length > 0 && _field.Session?.FocusedElement == _field;
    public override BRect OverlayBounds => IsOpen && !_field.GetVisibleBounds().IsEmpty ? _list.Bounds : BRect.Empty;

    protected override BSize MeasureCore(BSize availableSize) => _row.Measure(availableSize);

    protected override void ArrangeCore(BRect finalRect)
    {
        _row.Arrange(finalRect);
        ArrangeSuggestions();
    }

    private void ArrangeSuggestions()
    {
        if (!IsOpen || Session is not { } session) return;
        var viewport = session.Host.ViewportSize;
        var anchor = _field.GetVisibleBounds();
        if (anchor.IsEmpty) { _list.Arrange(BRect.Empty); return; }
        double below = viewport.Height - anchor.Bottom - 2;
        double above = anchor.Top - 2;
        double desired = _list.EffectiveItemHeight * _matches.Length + 4;
        bool placeBelow = below >= desired || below >= above;
        double height = Math.Max(0, Math.Min(desired, placeBelow ? below : above));
        double width = Math.Min(viewport.Width - anchor.Left, Math.Max(anchor.Width, 210));
        _list.Measure(new BSize(width, height));
        _list.Arrange(new BRect(anchor.Left, placeBelow ? anchor.Bottom + 2 : anchor.Top - height - 2, width, height));
        if (_list.SelectedItemId is { } selected) _list.ScrollIntoView(selected);
    }

    protected override void RenderCore(UiRenderContext context)
    {
        _row.Render(context);
        if (!OverlayBounds.IsEmpty) context.Defer(_list.Render);
    }

    protected override void OnAttached()
    {
        base.OnAttached();
        if (Session is { } session)
        {
            _attachedSession = session;
            session.SemanticChanged += FocusChanged;
        }
    }

    protected override void OnDetached()
    {
        if (_attachedSession is { } session) session.SemanticChanged -= FocusChanged;
        _attachedSession = null;
        Close();
        base.OnDetached();
    }

    private void FocusChanged(object? sender, UiSemanticChangedEventArgs args)
    {
        if (args.Change == UiSemanticChangeKind.FocusChanged && Session?.FocusedElement != _field) Close();
    }

    private void FieldChanged(object? sender, EventArgs args)
    {
        _dismissedText = null;
        Refresh();
    }

    private void ComposerChanged(object? sender, EventArgs args) => Refresh();

    private void Refresh()
    {
        if (_field.Session?.FocusedElement != _field || !_composer.CanEdit || !_book.IsReady || _book.IsBusy ||
            _dismissedText == _field.Text || Token(_field.Text) is not { } query)
        {
            Close();
            return;
        }

        IReadOnlyList<string> existing;
        try { existing = MailComposition.ParseRecipients(_field.Text[..query.Start]); }
        catch (ArgumentException) { Close(); return; }
        SavedRecipient[] rows = _book.Suggest(query.Prefix, limit: 500)
            .Where(row => !existing.Contains(row.Address, StringComparer.OrdinalIgnoreCase)).Take(8).ToArray();
        if (rows.Length == 0) { Close(); return; }
        if (_query == query && _matches.SequenceEqual(rows)) return;
        _query = query;
        string? selected = _list.SelectedItemId;
        _matches = rows;
        _list.SetItems(rows.Select(row => new UiListItem(row.Address, row.Name.Length > 0 ? row.Name : row.Address,
            row.Name.Length > 0 ? row.Address : null)));
        _list.SelectedItemId = rows.Any(row => row.Address == selected) ? selected : rows[0].Address;
        _list.Visibility = UiVisibility.Visible;
        ArrangeSuggestions();
        Invalidate(UiInvalidationKind.Render | UiInvalidationKind.Semantic);
    }

    private void Close()
    {
        if (_matches.Length == 0) return;
        _matches = [];
        _query = null;
        _list.Visibility = UiVisibility.Collapsed;
        Invalidate(UiInvalidationKind.Render | UiInvalidationKind.Semantic);
    }

    internal bool HandleKey(UiInputEvent input)
    {
        if (OverlayBounds.IsEmpty || input.Kind != UiInputEventKind.KeyboardKey || input.KeyTransition != KeyboardKeyTransition.Down ||
            input.KeyModifiers != KeyboardModifierState.None) return false;
        int selected = Math.Max(0, _list.SelectedIndex);
        switch (input.NativeKeyCode)
        {
            case 0x1B:
                _dismissedText = _field.Text;
                Close();
                return true;
            case 0x26:
            case 0x28:
                int next = Math.Clamp(selected + (input.NativeKeyCode == 0x26 ? -1 : 1), 0, _matches.Length - 1);
                _list.SelectedItemId = _matches[next].Address;
                _list.ScrollIntoView(_matches[next].Address);
                return true;
            case 0x09:
            case 0x0D:
                return _field.CaretIndex == _field.Text.Length && !_field.HasSelection && Insert(selected);
            default:
                return false;
        }
    }

    internal bool HandlePointer(UiInputEvent input)
    {
        if (input.Kind != UiInputEventKind.PointerButton || input.MouseButton != MouseButton.Left) return false;
        if (input.MouseButtonTransition == MouseButtonTransition.Down)
        {
            _pressedPopup = OverlayBounds.Contains(input.Position) ? OverlayBounds : BRect.Empty;
            return !_pressedPopup.IsEmpty;
        }
        if (_pressedPopup.IsEmpty) return false;
        var pressed = _pressedPopup;
        _pressedPopup = BRect.Empty;
        if (pressed.Contains(input.Position) && OverlayBounds.Contains(input.Position))
        {
            int index = (int)Math.Floor((input.Position.Y - _list.ContentBounds.Top + _list.VerticalOffset) / _list.EffectiveItemHeight);
            if (input.Position.X < _list.ContentBounds.Right && (uint)index < (uint)_matches.Length)
                Insert(index);
        }
        return true;
    }

    private bool Insert(int index)
    {
        if (_field.CaretIndex != _field.Text.Length || _field.HasSelection || _query is not { } query || !_composer.CanEdit || !_book.IsReady || _book.IsBusy ||
            !_book.Recipients.Contains(_matches[index])) return false;
        var recipient = _matches[index];
        _field.Text = _field.Text[..query.Start] + (query.Start == 0 ? "" : " ") +
            MailComposition.FormatMailbox(recipient.Address, recipient.Name) + ", ";
        _field.SetSelection(_field.Text.Length, 0);
        Close();
        return true;
    }

    // Only split on commas outside quoted display names and angle-bracketed addresses.
    internal static (int Start, string Prefix)? Token(string text)
    {
        bool quoted = false, escaped = false, angled = false;
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char current = text[i];
            if (escaped) { escaped = false; continue; }
            if (quoted && current == '\\') { escaped = true; continue; }
            if (current == '"') { quoted = !quoted; continue; }
            if (quoted) continue;
            if (current == '<') angled = true;
            else if (current == '>') angled = false;
            else if (current == ',' && !angled) start = i + 1;
        }
        var prefix = text[start..].Trim();
        return quoted || angled || prefix.Length == 0 || prefix.Contains('<') ? null : (start, prefix);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _field.TextChanged -= FieldChanged;
            _composer.Changed -= ComposerChanged;
            if (_attachedSession is { } session) session.SemanticChanged -= FocusChanged;
        }
        base.Dispose(disposing);
    }
}
