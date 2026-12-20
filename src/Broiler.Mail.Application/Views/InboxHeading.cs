// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   13
// Annotated:        0/13
// Exempt:           7
// Human-reviewed:   0/13
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       13
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Graphics.Geometry;
using Broiler.UI;
using Broiler.UI.Button.Standard;
using Broiler.UI.Edit.Standard;
using Broiler.UI.Label;
using Broiler.UI.Label.Standard;
using Broiler.UI.Panel.Standard;
using Broiler.UI.Standard;

namespace Broiler.Mail.Application.Views;

/// <summary>Folder name and counts for the messages currently loaded in the list.</summary>
internal sealed class InboxHeading : UiElement
{
    private readonly StandardLabel _folder = new()
    {
        TextStyle = StandardTextStyle.Subtitle, UseMnemonic = false, Trimming = UiTextTrimming.CharacterEllipsis,
    };

    private readonly StandardLabel _count = new()
    {
        TextStyle = StandardTextStyle.Caption, Role = StandardLabelRole.Muted, UseMnemonic = false,
    };

    internal const string FilterName = "Search loaded messages";

    public StandardEdit Filter { get; } = new()
    {
        AccessibleName = FilterName, PlaceholderText = FilterName + "…", MaxLength = 256,
    };

    public StandardButton ClearButton { get; } = new()
    {
        Text = "Clear", AccessibleName = "Clear loaded-message search", Visibility = UiVisibility.Collapsed,
    };

    private readonly Inset _content;

    public InboxHeading()
    {
        var labels = new StandardPanel { Spacing = 6 };
        labels.AddChild(_folder);
        labels.AddChild(_count);
        labels.AddChild(new SearchRow(Filter, ClearButton));
        Filter.TextChanged += (_, _) => ClearButton.Visibility = Filter.Text.Length == 0 ? UiVisibility.Collapsed : UiVisibility.Visible;
        ClearButton.Clicked += (_, _) =>
        {
            if (Filter.Session is { } session) session.SetFocus(Filter);
            Filter.Text = "";
        };
        _content = new Inset(labels, horizontal: 14, vertical: 10);
        AddChild(_content);
        Visibility = UiVisibility.Collapsed;
    }

    public void SetFolder(string mailbox, bool hasListControls)
    {
        _folder.Text = mailbox == "INBOX" ? "Inbox" : mailbox;
        // Search results and retry notices have their own heading or explanation.
        Visibility = !hasListControls && _count.Text.Length > 0 ? UiVisibility.Visible : UiVisibility.Collapsed;
    }

    public void UpdateCounts(int loaded, int unread, int? matches)
    {
        _count.Text = matches is { } count
            ? count == 0 ? "No matching messages" : $"{count} of {loaded} loaded"
            : loaded == 0 ? "" : $"{loaded} loaded · {unread} unread";
    }

    private sealed class SearchRow : UiElement
    {
        private readonly StandardEdit _filter;
        private readonly StandardButton _clear;
        private const double Gap = 6;

        public SearchRow(StandardEdit filter, StandardButton clear)
        {
            _filter = filter;
            _clear = clear;
            AddChild(filter);
            AddChild(clear);
        }

        protected override BSize MeasureCore(BSize availableSize)
        {
            var clearSize = _clear.Measure(availableSize);
            double reserved = clearSize.Width > 0 ? clearSize.Width + Gap : 0;
            var inputSize = _filter.Measure(new BSize(Math.Max(0, availableSize.Width - reserved), availableSize.Height));
            return new BSize(inputSize.Width + reserved, Math.Max(inputSize.Height, clearSize.Height));
        }

        protected override void ArrangeCore(BRect finalRect)
        {
            double clearWidth = Math.Min(finalRect.Width, _clear.DesiredSize.Width);
            double gap = clearWidth > 0 ? Gap : 0;
            _filter.Arrange(new BRect(finalRect.Left, finalRect.Top, Math.Max(0, finalRect.Width - clearWidth - gap), finalRect.Height));
            _clear.Arrange(new BRect(finalRect.Right - clearWidth, finalRect.Top, clearWidth, finalRect.Height));
        }
    }

    protected override BSize MeasureCore(BSize availableSize)
    {
        var desired = _content.Measure(availableSize);
        return new BSize(desired.Width, Math.Min(desired.Height, availableSize.Height));
    }

    protected override void ArrangeCore(BRect finalRect) => _content.Arrange(finalRect);

    protected override void RenderCore(UiRenderContext context)
    {
        context.RenderList.FillRect(Bounds, StandardControlPaint.GetTheme(this).SurfaceAlt);
        base.RenderCore(context);
    }
}
