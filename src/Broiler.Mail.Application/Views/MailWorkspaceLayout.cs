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
using Broiler.UI;
using Broiler.UI.Button.Standard;
using Broiler.UI.Panel;
using Broiler.UI.Panel.Standard;
using Broiler.UI.Splitter;
using Broiler.UI.Splitter.Standard;

namespace Broiler.Mail.Application.Views;

internal sealed class MailWorkspaceLayout : UiElement
{
    public const double ThreePaneWidth = 980;
    private readonly StandardSplitContainer _split = new();
    private readonly MeasuredWorkspace _workspace = new();
    private readonly StandardPanel _drawerHost = new() { LayoutMode = UiPanelLayoutMode.Dock, Visibility = UiVisibility.Collapsed };
    private readonly MailNavigationRail _rail;
    private readonly bool _compactTouchMode;
    private bool _inline, _drawer, _collapsed, _arranging;
    private double _width;
    private int _railWidth;

    public MailWorkspaceLayout(MailNavigationRail rail, int railWidth, bool collapsed, bool compactTouchMode = false)
    {
        _rail = rail;
        _compactTouchMode = compactTouchMode;
        Folders.IconPainter = MailIcons.Folders;
        _railWidth = Math.Clamp(railWidth, 180, 240);
        _collapsed = collapsed;
        _split.Orientation = UiSplitterOrientation.Vertical;
        _split.FirstPane = rail;
        _split.SecondPane = _workspace;
        _split.FirstPaneMinimumSize = 180;
        _split.SecondPaneMinimumSize = AdaptiveInboxLayout.TwoPaneWidth;
        _split.CollapseFirstPane();
        _split.Splitter.AccessibleName = "Folder pane width";
        _split.SplitterPositionChanged += (_, e) =>
        {
            if (_arranging || !_inline) return;
            int width = Math.Clamp((int)Math.Round(e.NewDistance), 180, 240);
            if (width != _railWidth)
            {
                _railWidth = width;
                PreferencesChanged?.Invoke();
            }
            InvalidateArrange();
        };
        Folders.Clicked += (_, _) => { if (!CloseDrawer()) OpenDrawer(); };
        AddChild(_split);
        AddChild(_drawerHost);
    }

    public StandardButton Folders { get; } = new() { Text = "Folders", AccessibleName = "Show mail folders", PaddingY = 3 };
    public MailNavigationRail Rail => _rail;
    public bool DrawerOpen => _drawer;
    public bool IsRailInline => _inline;
    public bool IsRailCollapsed => _collapsed;
    public int RailWidth => _railWidth;
    public event Action? PreferencesChanged;
    public event Action? DrawerChanged;

    public void AddPage(UiElement page) => _workspace.AddChild(page);
    public void ShowPage(UiElement page)
    {
        foreach (var child in _workspace.Children)
            child.Visibility = child == page ? UiVisibility.Visible : UiVisibility.Collapsed;
    }

    public void ToggleRail()
    {
        if (_compactTouchMode || _width < ThreePaneWidth)
        {
            if (!CloseDrawer()) OpenDrawer();
            return;
        }
        if (_drawer) CloseDrawer();
        _collapsed = !_collapsed;
        UpdateNavigationButton(new BSize(_width, 0));
        PreferencesChanged?.Invoke();
        InvalidateMeasure();
    }

    private void OpenDrawer()
    {
        _drawer = true;
        DrawerChanged?.Invoke();
        Folders.Text = "Back to mail";
        Folders.IconPainter = MailIcons.Previous;
        Folders.AccessibleName = "Close mail folders";
        InvalidateMeasure();
        Session?.Dispatcher.Post(() => { if (_drawer && !IsDisposed) Session?.SetFocus(_rail.Tree); });
    }

    public bool CloseDrawer()
    {
        if (!_drawer) return false;
        _drawer = false;
        DrawerChanged?.Invoke();
        Folders.Text = "Folders";
        Folders.IconPainter = MailIcons.Folders;
        Folders.AccessibleName = "Show mail folders";
        InvalidateMeasure();
        if (Session is { } session) session.SetFocus(Folders);
        return true;
    }

    public void UpdateNavigationButton(BSize size)
    {
        if (double.IsFinite(size.Width)) _width = size.Width;
        _inline = !_compactTouchMode && _width >= ThreePaneWidth && !_collapsed;
        if (_inline && _drawer)
        {
            _drawer = false;
            Folders.Text = "Folders";
            Folders.AccessibleName = "Show mail folders";
        }
        bool moveFocus = _inline && Session?.FocusedElement == Folders;
        Folders.Visibility = _inline ? UiVisibility.Collapsed : UiVisibility.Visible;
        if (moveFocus && Session is { } session) session.Dispatcher.Post(() => { if (_inline && !IsDisposed) session.SetFocus(_rail.Tree); });
    }

    private sealed class MeasuredWorkspace : UiElement
    {
        protected override BSize MeasureCore(BSize availableSize)
        {
            foreach (var page in Children)
                if (page.Visibility == UiVisibility.Visible) return page.Measure(availableSize);
            return BSize.Empty;
        }

        protected override void ArrangeCore(BRect finalRect)
        {
            foreach (var page in Children)
            {
                if (page.Visibility != UiVisibility.Visible) continue;
                page.Measure(finalRect.Size);
                page.Arrange(finalRect);
                return;
            }
        }
    }

    private void Adapt(BSize size)
    {
        double width = double.IsFinite(size.Width) ? size.Width : _width;
        _inline = !_compactTouchMode && width >= ThreePaneWidth && !_collapsed;
        bool overlay = _drawer && (_compactTouchMode || width >= AdaptiveInboxLayout.TwoPaneWidth);
        var focused = Session?.FocusedElement;
        bool retainRailFocus = focused is not null && focused.IsDescendantOf(_rail);
        if (overlay != (_rail.Parent == _drawerHost))
        {
            if (overlay)
            {
                _split.FirstPane = null;
                _drawerHost.AddChild(_rail);
            }
            else
            {
                _drawerHost.RemoveChild(_rail);
                _split.FirstPane = _rail;
            }
        }
        _drawerHost.Visibility = overlay ? UiVisibility.Visible : UiVisibility.Collapsed;
        if (_drawer && !overlay) _split.CollapseSecondPane();
        else if (_inline)
        {
            _split.RestorePanes();
            double extent = Math.Max(1, _width - _split.Splitter.PreferredSize.Width);
            _split.SplitterFraction = _railWidth / extent;
        }
        else _split.CollapseFirstPane();
        if (retainRailFocus && Session is { } session)
        {
            if (!_inline && !_drawer) session.SetFocus(Folders);
            else if (session.FocusedElement != focused) session.SetFocus(focused);
        }
    }

    protected override BSize MeasureCore(BSize size)
    {
        _arranging = true;
        try { Adapt(size); return _split.Measure(size); }
        finally { _arranging = false; }
    }

    protected override void ArrangeCore(BRect rect)
    {
        _arranging = true;
        try
        {
            Adapt(rect.Size);
            _split.Measure(rect.Size);
            _split.Arrange(rect);
            if (_drawerHost.Visibility == UiVisibility.Visible)
            {
                var drawer = new BRect(rect.Left, rect.Top, _compactTouchMode ? Math.Min(rect.Width, 360) : Math.Min(rect.Width, Math.Max(240, _railWidth)), rect.Height);
                _drawerHost.Measure(drawer.Size);
                _drawerHost.Arrange(drawer);
                if (Session is { } session && session.FocusedElement == Folders) session.SetFocus(_rail.Tree);
            }
        }
        finally { _arranging = false; }
    }
}
