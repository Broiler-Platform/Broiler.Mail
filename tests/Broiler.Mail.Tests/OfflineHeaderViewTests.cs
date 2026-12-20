using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Mail.Application.Views;
using Broiler.UI;
using Broiler.UI.Button.Standard;
using Broiler.UI.Forms.Standard;
using Broiler.UI.Standard;

namespace Broiler.Mail.Tests;

[Collection("UI theme")]
public sealed class OfflineHeaderViewTests
{
    [Theory]
    [InlineData(1d)]
    [InlineData(2d)]
    public async Task MailboxOptionsExposeUnifiedSyncAndKeepLegacyPagingControlsOutOfTheView(double scale)
    {
        using var fixture = await OfflineHeaderTests.Fixture.Create();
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
        var section = Assert.Single(All(root).OfType<FormSection>(), item => item.Content.AccessibleName == "Offline folder sync controls");
        Assert.False(section.IsExpanded);
        section.Toggle!.Click();
        session.RenderFrame();

        Assert.InRange(All(root).OfType<BoundedScrollArea>().Single(area => All(area).Contains(section)).Bounds.Height, 1, 168);
        Assert.Single(buttons, button => button.Text == "Sync offline folders");
        Assert.DoesNotContain(buttons, button => button.Text is "Receive selected-folder headers" or "Show saved headers" or "Download selected offline folders");
        Assert.Empty(fixture.Receiver.Calls);
    }
    private static IEnumerable<UiElement> All(UiElement root){yield return root;foreach(var child in root.Children)foreach(var nested in All(child))yield return nested;}
    private sealed class Host:IUiHost
    {public BSize ViewportSize=>new(640,480);public double Scale=>1;public BRenderList CreateRenderList(int capacity=0)=>new(capacity);public void Invalidate(UiInvalidation value){}public void Present(BRenderList value){}}
}
