// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   9
// Annotated:        0/9
// Exempt:           8
// Human-reviewed:   0/9
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       9
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Graphics.Geometry;
using Broiler.Input.Mouse;
using Broiler.Mail.Application.ViewModels;
using Broiler.UI;
using Broiler.UI.Button;
using Broiler.UI.Button.Standard;
using Broiler.UI.Panel;
using Broiler.UI.Panel.Standard;
using Broiler.UI.TreeView;
using Broiler.UI.TreeView.Standard;
using Broiler.UI.Standard;
using Broiler.UI.Label.Standard;
using Broiler.UI.Menu;

namespace Broiler.Mail.Application.Views;

internal sealed class MailNavigationRail : UiElement
{
    private readonly StandardPanel _panel = new() { LayoutMode = UiPanelLayoutMode.Dock };
    private readonly StandardButton _refresh = new() { Text = "Refresh folders" };
    private TreeNodeId _selected;
    private readonly MailContextMenu _context = new("Folder context menu");
    private readonly InboxViewModel _inbox;
    private readonly Func<MailNavigationTarget, string, Task> _runContext;

    public MailNavigationRail(MailNavigationTreeDataSource source, Func<MailNavigationTarget, Task> navigate, InboxViewModel inbox,
        Func<MailNavigationTarget, string, Task> runContext)
    {
        Source = source;
        _inbox = inbox;
        _runContext = runContext;
        Tree = new StandardTreeView { DataSource = source, AccessibleName = "Mail folders" };
        _refresh.Clicked += UiAsync.Handler<UiButtonClickEventArgs>(async (_, _) => await inbox.RefreshFoldersAsync());
        inbox.Changed += (_, _) => Refresh();
        Refresh();
        var actions = new Inset(_refresh, 10, 8)
        {
            Visibility = inbox.SupportsFolders ? UiVisibility.Visible : UiVisibility.Collapsed,
        };
        _panel.AddChild(actions);
        _panel.SetDock(actions, UiDock.Bottom);
        var heading = new Inset(new StandardLabel { Text = "Mail folders", TextStyle = StandardTextStyle.Subtitle }, 12, 8);
        _panel.AddChild(heading);
        _panel.SetDock(heading, UiDock.Top);
        _panel.AddChild(Tree);
        AddChild(_panel);
        AddChild(_context);

        Tree.NodeActivated += UiAsync.Handler<TreeNodeEventArgs>(async (_, e) =>
        {
            if (Source.Target(e.Node) is { Destination: not MailDestination.Account } target) await navigate(target);
            else Tree.ToggleExpansion(e.Node);
        });

        void Refresh()
        {
            if (_refresh.IsDisposed) return;
            _refresh.IsEnabled = inbox.CanRefreshFolders;
            _refresh.ToolTipText = inbox.FolderDiscoveryNotice ?? "Refresh the selected account's server folder list";
        }
    }

    public StandardTreeView Tree { get; }
    public MailNavigationTreeDataSource Source { get; }
    internal void AddAccountControls(UiElement controls)
    {
        // Measure the account picker with bounded height so the folder list can still scroll.
        var accountArea = new BoundedScrollArea(controls, 0.35, "Account controls");
        _panel.InsertChild(0, accountArea);
        _panel.SetDock(accountArea, UiDock.Top);
    }

    public void Select(TreeNodeId id)
    {
        if (_selected == id || !Source.Contains(id)) return;
        _selected = id;
        Tree.RevealNode(id, Source.Ancestors(id));
        Tree.SetSelection([id]);
    }

    protected override void RenderCore(UiRenderContext context)
    {
        context.RenderList.FillRect(Bounds, StandardControlPaint.GetTheme(this).SurfaceAlt);
        base.RenderCore(context);
    }
    protected override BSize MeasureCore(BSize size) => _panel.Measure(size);
    protected override void ArrangeCore(BRect rect) => _panel.Arrange(rect);

    internal bool TryOpenContext(UiInputEvent input)
    {
        if (!Tree.CanFocus || Session?.ModalElement is not null) return false;
        bool pointer = MailContextMenu.IsPointer(input);
        if (!pointer && !(MailContextMenu.IsKeyboard(input) && Session?.FocusedElement == Tree)) return false;
        int index = pointer ? Tree.HitTestRow(input.Position) :
            Tree.Rows.ToList().FindIndex(row => row.Id == Tree.FocusedNode);
        if ((uint)index >= (uint)Tree.Rows.Count) return false;
        var id = Tree.Rows[index].Id;
        if (Source.Target(id) is not { Destination: MailDestination.Folder or MailDestination.Account } target) return false;

        bool current = target.Account == _inbox.CurrentAccountProfile?.Id;
        bool selectable = target.Mailbox is { } mailbox &&
            (!current || _inbox.Folders.Any(folder => folder.MailboxId == mailbox && folder.IsSelectable));
        var items = new List<UiMenuItem>();
        if (selectable && target.Mailbox is { } name)
        {
            void Add(string id, string label, bool enabled) => items.Add(new UiMenuItem(id, label) { IsEnabled = enabled });
            Add("receive", "Receive folder", !_inbox.IsWorkOffline && !_inbox.IsBusy &&
                (!current || !_inbox.IsSavedOnlyFolder(name) && _inbox.CurrentAccountProfile is { IsEnabled: true }));
            Add("offline", "Keep folder offline", current && _inbox.CanToggleOffline(name));
            items[^1].IsCheckable = true;
            items[^1].IsChecked = current && _inbox.OfflineFolders.Contains(name, StringComparer.Ordinal);
            Add("pin", current && _inbox.PinnedFolders.Contains(name, StringComparer.Ordinal) ? "Unpin folder" : "Pin folder",
                current && _inbox.CanPinFolder(name));
            Add("startup", "Use at startup", current && _inbox.CanSetStart(name));
            items.Add(MailMenuButton.Separator("folder-end"));
        }
        items.Add(new UiMenuItem("refresh", "Refresh folders") { IsEnabled = !current || _inbox.CanRefreshFolders });
        items.Add(new UiMenuItem("account", "Account settings…"));
        Tree.SetSelection([id]);
        double x = pointer ? input.Position.X : Tree.Bounds.Left + 14;
        double y = pointer ? input.Position.Y : Math.Clamp(Tree.Bounds.Top + (index - Tree.FirstVisibleRow + 1) * Tree.RowHeight,
            Tree.Bounds.Top, Tree.Bounds.Bottom);
        return _context.Open(Tree, new BRect(x, y, 0, 0), MailMenuButton.Tidy(items),
            command => Source.Contains(id) && Source.Target(id) == target ? _runContext(target, command) : Task.CompletedTask);
    }

    protected override bool OnInput(UiInputEvent input)
    {
        if (TryOpenContext(input)) return true;
        // StandardTreeView selects on press. Activate the selected row on release; an
        // expander click only changes expansion and leaves a different row selected.
        if (input.Kind != UiInputEventKind.PointerButton || input.MouseButton != MouseButton.Left ||
            input.MouseButtonTransition != MouseButtonTransition.Up || !Tree.Bounds.Contains(input.Position))
            return false;
        int index = Tree.HitTestRow(input.Position);
        if (index < 0 || !Tree.Selection.Contains(Tree.Rows[index].Id)) return false;
        // Handle branch labels on release. The chevron is already handled by the tree on press.
        var row = Tree.Rows[index];
        if (row.HasChildren && Tree.Bounds.Left + 20 + row.Depth * 16 >= input.Position.X) return false;
        Tree.ActivateNode(row.Id);
        return true;
    }
}
