// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   7
// Annotated:        0/7
// Exempt:           4
// Human-reviewed:   0/7
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       7
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Graphics.Geometry;
using Broiler.UI;
using Broiler.UI.Button.Standard;
using Broiler.UI.ListView.Standard;
using Broiler.UI.Panel;
using Broiler.UI.Panel.Standard;
using Broiler.UI.Splitter;
using Broiler.UI.Splitter.Standard;

namespace Broiler.Mail.Application.Views;

/// <summary>A mail-record list with a persistent details pane and compact back navigation.</summary>
internal sealed class MailRecordWorkspace : UiElement
{
    private readonly AdaptiveInboxLayout _layout;
    private readonly StandardButton _back = new() { Text = "Back to list" };
    private bool _reading;

    public MailRecordWorkspace(StandardListView list, UiElement detail, params UiElement[] listHeader)
    {
        List = list;
        list.ItemPresenter = StandardTwoLineListItemPresenter.Instance;
        var rows = new StandardPanel { LayoutMode = UiPanelLayoutMode.Dock };
        foreach (var header in listHeader) { rows.AddChild(header); rows.SetDock(header, UiDock.Top); }
        rows.AddChild(list);
        var reading = new StandardPanel { LayoutMode = UiPanelLayoutMode.Dock };
        var back = new Inset(_back, 8, 4) { Visibility = UiVisibility.Collapsed };
        reading.AddChild(back);
        reading.SetDock(back, UiDock.Top);
        reading.AddChild(detail);
        var split = new StandardSplitContainer
        {
            Orientation = UiSplitterOrientation.Vertical,
            FirstPane = rows,
            SecondPane = reading,
            FirstPaneMinimumSize = AdaptiveInboxLayout.ListReadableWidth,
            SecondPaneMinimumSize = AdaptiveInboxLayout.ReaderReadableWidth,
            SplitterFraction = 0.37,
        };
        _layout = new(split, () => _reading)
        {
            HitsMessageRow = point => list.ContentBounds.Contains(point) &&
                (point.Y - list.ContentBounds.Top + list.VerticalOffset) / list.EffectiveItemHeight < list.Items.Count,
        };
        _layout.ListClicked += (_, _) => RowClicked?.Invoke();
        _back.IsEnabled = false;
        _layout.ModeChanged += (_, _) =>
        {
            _back.IsEnabled = _layout.ShowsReaderOnly;
            back.Visibility = _layout.ShowsReaderOnly ? UiVisibility.Visible : UiVisibility.Collapsed;
        };
        _back.Clicked += (_, _) => GoBack();
        AddChild(_layout);
    }

    private StandardListView List { get; }
    public event Action? RowClicked;

    public void ShowDetails()
    {
        if (_reading) return;
        _reading = true;
        _layout.Refresh();
        if (_layout.ShowsReaderOnly && Session is { } session) session.SetFocus(_back);
    }

    public bool GoBack()
    {
        bool wasCompactReader = _layout.ShowsReaderOnly;
        _reading = false;
        _layout.Refresh();
        if (wasCompactReader && Session is { } session) session.SetFocus(List);
        return wasCompactReader;
    }

    protected override BSize MeasureCore(BSize size) => _layout.Measure(size);
    protected override void ArrangeCore(BRect rect) => _layout.Arrange(rect);
}
