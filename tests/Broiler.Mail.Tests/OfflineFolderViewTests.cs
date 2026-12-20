using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Mail.Application.Views;
using Broiler.Mail.Core.Messages;
using Broiler.UI;
using Broiler.UI.Button.Standard;
using Broiler.UI.Forms.Standard;
using Broiler.UI.Standard;

namespace Broiler.Mail.Tests;

[Collection("UI theme")]
public sealed class OfflineFolderViewTests
{
    [Theory]
    [InlineData(1d)]
    [InlineData(2d)]
    public async Task OfflineSyncDisclosesOneActionAndAllowsCancelDuringBodyFetch(double scale)
    {
        using var fixture = await OfflineHeaderTests.Fixture.Create();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<MailMessageBody>(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Receiver.FetchBody = (_, token) => { entered.TrySetResult(); return release.Task.WaitAsync(token); };
        using var model = await fixture.Model();
        using var root = new InboxView(model).CreateContent();
        using var session = new StandardUiSessionBuilder().Build(new Host());
        session.AddRoot(root);
        var theme = StandardThemeTokens.Light.WithTextScale(scale);
        StandardControlPaint.SetSessionTheme(session, theme);
        StandardThemeController.ApplyToSubtree(root, theme);
        session.RenderFrame();

        var buttons = All(root).OfType<StandardButton>().ToArray();
        buttons.Single(button => button.Text == "Mailbox options").Click();
        var group = Assert.Single(All(root).OfType<FormSection>(), item => item.Content.AccessibleName == "Offline folder sync controls");
        Assert.False(group.IsExpanded);
        group.Toggle!.Click();
        session.RenderFrame();
        Assert.Same(group.Content, group.Toggle.Controls);
        var sync = Assert.Single(buttons, button => button.Text == "Sync offline folders");
        var cancel = Assert.Single(buttons, button => button.Text == "Cancel offline sync");
        Assert.True(sync.CanFocus);
        Assert.False(sync.IsDefault);
        Assert.Empty(fixture.Receiver.Calls);
        session.SetFocus(sync);
        var running = model.SyncOfflineFoldersAsync();
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        session.RenderFrame();
        Assert.Same(cancel, session.FocusedElement);
        Assert.True(cancel.CanFocus);
        cancel.Click();
        await running;

        Assert.True(model.ProblemIsOfflineSync);
        Assert.Contains(buttons, button => button.Text == "Retry offline folder sync" && button.IsEnabled);
        var mailbox = new MailboxKey(fixture.Account.Id, "INBOX", 7);
        Assert.Equal(50, (await fixture.Cache.ReadSummariesAsync(mailbox, 50)).Count);
        Assert.Null(await fixture.Cache.ReadBodyAsync(mailbox, 101));
    }
    private static IEnumerable<UiElement> All(UiElement root)
    { yield return root; foreach (var child in root.Children) foreach (var row in All(child)) yield return row; }
    private sealed class Host : IUiHost
    {
        public BSize ViewportSize => new(640, 480); public double Scale => 1;
        public BRenderList CreateRenderList(int capacity = 0) => new(capacity);
        public void Invalidate(UiInvalidation invalidation) { } public void Present(BRenderList renderList) { }
    }
}
