using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Mail.Application;
using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Application.Views;
using Broiler.Mail.Infrastructure.Persistence;
using Broiler.UI;
using Broiler.UI.ListView.Standard;
using Broiler.UI.Standard;
using Broiler.Mail.Core.Messages;
using Broiler.UI.TreeView.Standard;

namespace Broiler.Mail.Tests;

[Collection("UI theme")]
public sealed class MailNavigationTreeTests
{
    [Fact]
    public void SingleAccountIsFlatAndHierarchyKeepsStableNodeIdsAcrossRefresh()
    {
        var account = TestDirectory.Profile();
        var source = new MailNavigationTreeDataSource();
        var projects = MailNavigationTreeDataSource.Id(MailDestination.Folder, account.Id, "Projects");
        var folder = MailNavigationTreeDataSource.Id(MailDestination.Folder, account.Id, "Projects.Studio");
        MailNavigationAccount Entry(int unread) => new(account,
            [new("Projects", ".", false, ["\\Noselect"]), new("Projects.Studio", ".", true, [])],
            [], unread, 2, 1, true);
        source.Update([Entry(4)], unified: true, originals: true, starred: true);
        Assert.Equal("Inbox", source.GetPresentation(source.GetChild(source.Root, 0)).Label);
        Assert.Equal("4", source.GetPresentation(source.GetChild(source.Root, 0)).SecondaryLabel);
        Assert.Null(source.Target(projects));
        Assert.Equal(folder, source.GetChild(projects, 0));
        Assert.Equal("Studio", source.GetPresentation(folder).Label);

        using var tree = new StandardTreeView { DataSource = source };
        tree.Expand(projects);
        tree.SetSelection([folder]);
        source.Update([Entry(5)], unified: true, originals: true, starred: true);
        Assert.True(tree.IsExpanded(projects));
        Assert.Equal(folder, Assert.Single(tree.Selection));
    }

    [Fact]
    public void MultipleAccountsUseConfiguredOrderAndShowDisabledAccounts()
    {
        var first = TestDirectory.Profile();
        var second = TestDirectory.Profile() with { IsEnabled = false };
        var third = TestDirectory.Profile();
        var source = new MailNavigationTreeDataSource();
        source.Update([Entry(first), Entry(second), Entry(third)], unified: true, originals: false, starred: false);
        Assert.Equal(MailNavigationTreeDataSource.Id(MailDestination.Unified), source.GetChild(source.Root, 0));
        Assert.Equal(MailNavigationTreeDataSource.Id(MailDestination.Account, first.Id), source.GetChild(source.Root, 1));
        Assert.Equal("Offline", source.GetPresentation(source.GetChild(source.Root, 2)).SecondaryLabel);
        Assert.Equal(MailNavigationTreeDataSource.Id(MailDestination.Account, third.Id), source.GetChild(source.Root, 3));
        static MailNavigationAccount Entry(Core.Accounts.AccountProfile account) => new(account, [], [], 0, 0, 0, false);
    }

    [Theory]
    [InlineData(1d)]
    [InlineData(2d)]
    public async Task WorkspaceResizeKeepsSelectionAndAllVisiblePanesInsideWindow(double textScale)
    {
        using var directory = new TestDirectory();
        var account = TestDirectory.Profile();
        var receiver = new FolderNavigationTests.FolderReceiver();
        using var modelInbox = new InboxViewModel(receiver, new ImmediateUiDispatcher());
        var model = new MailShellViewModel(
            new(new JsonAccountStore(directory.File("account.json")), new TestCredentialStore(), receiver, new ImmediateUiDispatcher(), account, null),
            new(new JsonSettingsStore(directory.File("settings.json")), new ImmediateUiDispatcher(), new(), null),
            modelInbox);
        await modelInbox.ReceiveAsync();
        await modelInbox.SelectAsync(Assert.Single(modelInbox.Messages).Key);
        using var shell = new MailShellView(model);
        var host = new Host();
        var dispatcher = new TestQueueDispatcher();
        using var session = new StandardUiSessionBuilder().WithDispatcher(dispatcher).Build(host);
        shell.Attach(session);
        var theme = StandardThemeTokens.Light.WithTextScale(textScale);
        StandardControlPaint.SetSessionTheme(session, theme);
        StandardThemeController.ApplyToSubtree(shell.Window, theme);
        Render();
        shell.Inbox.OpenReaderForReply();
        var key = modelInbox.SelectedMessage!.Key;
        var list = Children(shell.GetContent("inbox")).OfType<StandardListView>().Single();
        session.SetFocus(list);
        foreach (var (width, height) in new[] { (1100, 720), (640, 480), (800, 600), (1920, 1080), (1100, 720) })
        {
            host.Size = new(width, height);
            shell.Window.InvalidateMeasure();
            Render();
            Assert.Equal(key, modelInbox.SelectedMessage?.Key);
            Assert.Equal(width >= 980, shell.Workspace.IsRailInline);
            var rail = shell.Workspace.Rail.Tree.GetVisibleBounds();
            if (width >= 980) Assert.InRange(rail.Width, 180, 240);
            else Assert.True(rail.IsEmpty);
            var area = shell.GetContent("inbox").GetVisibleBounds();
            Assert.InRange(area.Right, width - 1, width);
            Assert.InRange(area.Bottom, 1, height);
            Assert.NotNull(session.FocusedElement);
            Assert.False(session.FocusedElement!.GetVisibleBounds().IsEmpty);
            if (width >= 688) Assert.InRange(list.GetVisibleBounds().Width, 279, width);
        }
        void Render() { dispatcher.Drain(); session.RenderFrame(); dispatcher.Drain(); session.RenderFrame(); }
    }

    private static IEnumerable<UiElement> Children(UiElement root)
    {
        yield return root;
        foreach (var child in root.Children)
            foreach (var descendant in Children(child)) yield return descendant;
    }

    private sealed class Host : IUiHost
    {
        public BSize Size { get; set; } = new(1100, 720);
        public BSize ViewportSize => Size;
        public double Scale => 1;
        public BRenderList CreateRenderList(int capacity = 0) => new(capacity);
        public void Invalidate(UiInvalidation value) { }
        public void Present(BRenderList value) { }
    }
}
