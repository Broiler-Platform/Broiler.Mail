using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Application.Views;
using Broiler.Mail.Infrastructure.Persistence;
using Broiler.UI;
using Broiler.UI.Button.Standard;
using Broiler.UI.ListView.Standard;
using Broiler.UI.RichEdit.Standard;
using Broiler.UI.Standard;
using Broiler.UI.Window.Standard;

namespace Broiler.Mail.Tests;

[Collection("UI theme")]
public sealed class SavedDraftsViewTests
{
    [Theory]
    [InlineData(640, 480)]
    [InlineData(1100, 720)]
    public async Task PopupKeepsEditorBoundsAndFocusesKeepBeforeRemoving(int width, int height)
    {
        using var directory = new TestDirectory(); var account = TestDirectory.Profile(); var drafts = new JsonDraftStore(directory.File("drafts.json"));
        using var model = new ComposerViewModel(drafts); model.SetAccount(account); model.StartNew(); model.Edit("a@example.test", "", "", "First fixture", "First body"); await model.ParkDraftAsync();
        model.StartNew(); model.Edit("b@example.test", "", "", "Open fixture", "Open body"); await model.SaveAsync();
        using var inbox = new InboxViewModel(new TestMailReceiver(), new ImmediateUiDispatcher());
        var composer = new ComposerView(model, inbox);
        using var session = new StandardUiSessionBuilder().Build(new Host(width, height));
        var window = new StandardWindow();
        var surface = composer.CreateContent();
        window.AddChild(surface);
        session.AddRoot(window);
        session.RenderFrame();

        var trigger = Button(surface, "Drafts (1) ▾");
        var editor = All(surface).OfType<StandardRichEdit>().Single();
        var editorBounds = editor.Bounds;
        trigger.Click();
        session.RenderFrame();
        var popup = Assert.IsType<Broiler.UI.Dialog.Standard.StandardDialog>(composer.Drafts?.Popup);
        Assert.Same(popup, session.ModalElement);
        Assert.Equal(editorBounds, editor.Bounds);
        Assert.True(window.Bounds.Intersect(popup.Bounds) == popup.Bounds);

        var picker = All(popup).OfType<StandardListView>().Single();
        Assert.Same(picker, session.FocusedElement);
        Assert.Equal("First fixture", Assert.Single(picker.Items).Text);
        Assert.Equal(model.SavedDrafts[0].Draft.Id.ToString(), picker.SelectedItemId);
        Button(popup, "Remove…").Click();
        Assert.NotNull(model.SavedDraftRemoval);
        var confirm = Button(popup, "Remove permanently");
        Assert.False(confirm.IsDefault);
        Assert.True(confirm.IsEnabled);
        var keep = Button(popup, "Keep saved draft");
        Assert.Same(keep, session.FocusedElement);
        keep.Click();
        Assert.Null(model.SavedDraftRemoval);
        Assert.Single(model.SavedDrafts);
        Assert.Equal("Open body", model.PlainText);
        Assert.Single((await drafts.LoadAsync()).SavedDrafts!);

        var close = Button(popup, "Close");
        Assert.False(close.GetVisibleBounds().IsEmpty);
        close.Click();
        Assert.Null(composer.Drafts?.Popup);
        Assert.Same(trigger, session.FocusedElement);
    }

    private static StandardButton Button(UiElement root, string text) =>
        All(root).OfType<StandardButton>().Single(button => button.Text == text);

    private static IEnumerable<UiElement> All(UiElement root)
    { yield return root; foreach (var child in root.Children) foreach (var row in All(child)) yield return row; }
    private sealed class Host(int width, int height) : IUiHost
    {
        public BSize ViewportSize => new(width, height); public double Scale => 1;
        public BRenderList CreateRenderList(int capacity = 0) => new(capacity);
        public void Invalidate(UiInvalidation invalidation) { } public void Present(BRenderList renderList) { }
    }
}
