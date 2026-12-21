using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Mail.Application;
using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Application.Views;
using Broiler.Mail.Core.Accounts;
using Broiler.UI.Forms.Standard;
using Broiler.UI.Forms;
using Broiler.Mail.Infrastructure.Persistence;
using Broiler.UI;
using Broiler.UI.Button.Standard;
using Broiler.UI.Edit.Standard;
using Broiler.UI.ComboBox.Standard;
using Broiler.UI.Label.Standard;
using Broiler.UI.Panel.Standard;
using Broiler.UI.Standard;

using Broiler.UI.TabView.Standard;

namespace Broiler.Mail.Tests;

[Collection("UI theme")]
public sealed class FormExperienceTests
{
    [Theory]
    [InlineData(1d)]
    [InlineData(2d)]
    public void SwitchingToAShorterAccountTabShrinksTheScrollableContent(double scale)
    {
        using var directory = new TestDirectory();
        var profile = TestDirectory.Profile();
        profile = profile with { OutgoingServer = profile.IncomingServer with { Host = "smtp.example.test", Port = 587 } };
        var model = new AccountProfileViewModel(new JsonAccountStore(directory.File("account.json")),
            new TestCredentialStore(), new TestMailReceiver(), new ImmediateUiDispatcher(), profile, null);
        using var surface = Assert.IsType<FormSurface>(new AccountProfileView(model).CreateContent());
        using var session = new StandardUiSessionBuilder().Build(new Host(640, 480));
        session.AddRoot(surface);
        var theme = StandardThemeTokens.Light.WithTextScale(scale);
        StandardControlPaint.SetSessionTheme(session, theme);
        StandardThemeController.ApplyToSubtree(surface, theme);
        var tabs = Assert.Single(Descendants(surface).OfType<StandardTabView>());
        var scroll = surface.Content.Scroll;

        Assert.True(tabs.SelectTab("smtp"));
        session.RenderFrame();
        double smtpExtent = scroll.ExtentSize.Height;
        Assert.True(scroll.ScrollToEnd());
        session.RenderFrame();

        Assert.True(tabs.SelectTab("sent-copy"));
        session.RenderFrame();
        Assert.True(scroll.ExtentSize.Height < smtpExtent);
        Assert.InRange(scroll.VerticalOffset, 0, Math.Max(0, scroll.ExtentSize.Height - scroll.ViewportSize.Height) + 1);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(2.0)]
    public async Task SignatureEditorCapturesPlainTextAndSavesItWithAccount(double scale)
    {
        using var directory = new TestDirectory(); var profile = TestDirectory.Profile();
        var store = new JsonAccountStore(directory.File("account.json"));
        var model = new AccountProfileViewModel(store, new TestCredentialStore(), new TestMailReceiver(), new ImmediateUiDispatcher(), profile, null);
        using var root = new AccountProfileView(model).CreateContent();
        using var session = new StandardUiSessionBuilder().Build(new Host(640, 480)); session.AddRoot(root);
        var theme = StandardThemeTokens.Light.WithTextScale(scale); StandardControlPaint.SetSessionTheme(session, theme); StandardThemeController.ApplyToSubtree(root, theme);
        session.RenderFrame();
        var editor = Descendants(root).OfType<Broiler.UI.RichEdit.Standard.StandardRichEdit>().Single(control => control.AccessibleName == "Account signature");
        var aliases = Descendants(root).OfType<Broiler.UI.RichEdit.Standard.StandardRichEdit>().Single(control => control.AccessibleName == "Sender aliases (one address per line)");
        aliases.SetPlainText("alias@example.test"); Assert.Equal("alias@example.test", model.SenderAliases);
        var tabs = Descendants(root).OfType<StandardTabView>().Single();
        Assert.True(tabs.SelectTab("defaults"));
        var defaults = tabs.SelectedTab!.Content!;
        Descendants(defaults).OfType<StandardEdit>().Single().Text = "alias@example.test";
        var policies = Descendants(defaults).OfType<StandardComboBox>().ToArray(); policies[0].SelectedIndex = 1; policies[1].SelectedIndex = 1;
        var replySignature = Descendants(defaults).OfType<Broiler.UI.RichEdit.Standard.StandardRichEdit>().Single(); replySignature.SetPlainText("Reply fixture");
        Assert.Equal("alias@example.test", model.DefaultSenderAddress); Assert.True(model.ReplyFromReceivingAlias); Assert.True(model.UseSeparateReplySignature); Assert.Equal("Reply fixture", model.ReplySignature);
        editor.SetPlainText("Kind regards\nSignature fixture");
        Assert.Equal(editor.GetPlainText(), model.Signature); Assert.False(editor.IsReadOnly);
        await model.SaveAsync(); var saved = (await store.LoadAsync()).Single(); Assert.Equal(model.Signature, saved.Signature); Assert.Equal("alias@example.test", saved.SenderAliases); Assert.Equal("alias@example.test", saved.DefaultSenderAddress); Assert.True(saved.ReplyFromReceivingAlias); Assert.Equal("Reply fixture", saved.ReplySignature);
    }

    [Fact]
    public async Task InvalidAdvancedFieldExpandsAndConnectionCancellationRemainsReachable()
    {
        using var directory = new TestDirectory();
        var profile = TestDirectory.Profile();
        profile = profile with { OutgoingServer = profile.IncomingServer with { Host = "smtp.example.test", Port = 587 } };
        var receiver = new TestMailReceiver { Test = token => Task.Delay(Timeout.InfiniteTimeSpan, token) };
        var model = new AccountProfileViewModel(new JsonAccountStore(directory.File("account.json")),
            new TestCredentialStore(), receiver, new ImmediateUiDispatcher(), profile, null);
        using var surface = new AccountProfileView(model).CreateContent();
        using var session = new StandardUiSessionBuilder().Build(new Host(640, 480));
        session.AddRoot(surface);
        var tabs = Descendants(surface).OfType<StandardTabView>().Single();
        Assert.True(tabs.SelectTab("sent-copy"));
        var advanced = tabs.SelectedTab!.Content!;
        var handling = Descendants(advanced).OfType<StandardComboBox>().Single();
        handling.SelectedIndex = (int)SentCopyMode.AppendToFolder;
        model.SentCopyMode = SentCopyMode.AppendToFolder;
        tabs.SelectTab("smtp");
        await model.SaveAsync();
        Assert.Equal("SentFolder", model.ValidationField);
        Assert.Equal("sent-copy", tabs.SelectedTab?.Id);
        Assert.Same(Descendants(advanced).OfType<StandardEdit>().Single(), session.FocusedElement);
        model.SentCopyMode = SentCopyMode.NotConfigured;
        handling.SelectedIndex = 0;
        var pending = model.TestConnectionAsync();
        session.RenderFrame();
        var cancel = Descendants(surface).OfType<StandardButton>().Single(b => b.Text == "Cancel test");
        Assert.Equal(FeedbackKind.Progress, model.StatusKind);
        Assert.True(cancel.IsEnabled);
        Assert.Equal(UiVisibility.Visible, cancel.Visibility);
        Assert.InRange(cancel.Bounds.Bottom, 1, 480);
        session.SetFocus(cancel);
        cancel.Click();
        await pending;
        Assert.Equal(UiVisibility.Collapsed, cancel.Visibility);
        Assert.Equal("Test connection", Assert.IsType<StandardButton>(session.FocusedElement).Text);
        Assert.Equal(FeedbackKind.Information, model.StatusKind);
    }

    [Fact]
    public async Task InvalidSettingsFocusTheFieldAndSuccessfulRetryPreservesSplitter()
    {
        using var directory = new TestDirectory();
        var store = new JsonSettingsStore(directory.File("settings.json"));
        var model = new SettingsViewModel(store, new ImmediateUiDispatcher(), new() { InboxSplitterFraction = 0.63 }, null);
        using var surface = new SettingsView(model).CreateContent();
        using var session = new StandardUiSessionBuilder().Build(new Host(640, 480));
        session.AddRoot(surface);
        session.RenderFrame();
        var field = Descendants(surface).OfType<FormField>().Single(f => f.Label.Text.StartsWith("Initial window height"));
        var edit = Assert.IsType<StandardEdit>(field.Control);
        edit.Text = model.WindowHeight = "wrong";
        await model.SaveAsync();
        session.RenderFrame();
        Assert.Equal("WindowHeight", model.ValidationField);
        Assert.Equal(FeedbackKind.Error, model.StatusKind);
        Assert.Same(edit, session.FocusedElement);
        Assert.True(edit.IsEnabled);
        Assert.Contains("whole number", field.Error);
        Assert.True(field.GetSemanticNode().State.HasFlag(UiSemanticState.Invalid));
        var scroll = Assert.IsType<FormSurface>(surface).Content.Scroll;
        Assert.InRange(edit.Bounds.Bottom, scroll.ContentBounds.Top, scroll.ContentBounds.Bottom + 1);
        edit.Text = model.WindowHeight = "720";
        Assert.Empty(field.Error);
        await model.SaveAsync();
        Assert.Null(model.ValidationField);
        Assert.Equal(FeedbackKind.Success, model.StatusKind);
        Assert.Equal(0.63, model.Settings.InboxSplitterFraction);
        Assert.Equal(720, model.Settings.WindowHeight);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(2.0)]
    public async Task InvalidFolderOverrideExpandsMappingAndRevealsItsField(double scale)
    {
        using var directory = new TestDirectory(); var profile = TestDirectory.Profile();
        var model = new AccountProfileViewModel(new JsonAccountStore(directory.File("account.json")),
            new TestCredentialStore(), new TestMailReceiver(), new ImmediateUiDispatcher(), profile, null);
        using var surface = new AccountProfileView(model).CreateContent();
        using var session = new StandardUiSessionBuilder().Build(new Host(640, 480)); session.AddRoot(surface);
        var theme = StandardThemeTokens.Light.WithTextScale(scale);
        StandardControlPaint.SetSessionTheme(session, theme); StandardThemeController.ApplyToSubtree(surface, theme); session.RenderFrame();
        var tabs = Descendants(surface).OfType<StandardTabView>().Single();
        tabs.SelectTab("folders");
        var section = tabs.SelectedTab!.Content!;
        var edit = Assert.IsType<StandardEdit>(Descendants(section).OfType<StandardLabel>().Single(label => label.Text.StartsWith("Trash role override")).Target);
        edit.Text = " "; tabs.SelectTab("incoming");
        await model.SaveAsync(); session.RenderFrame();
        Assert.Equal("FolderOverrides.Trash", model.ValidationField); Assert.Equal("folders", tabs.SelectedTab?.Id);
        Assert.Same(edit, session.FocusedElement);
        var scroll = Assert.IsType<FormSurface>(surface).Content.Scroll;
        Assert.InRange(edit.Bounds.Top, scroll.ContentBounds.Top - 1, scroll.ContentBounds.Bottom);
        Assert.InRange(edit.Bounds.Bottom, scroll.ContentBounds.Top, scroll.ContentBounds.Bottom + 1);
    }

    private static IEnumerable<UiElement> Descendants(UiElement element)
    {
        yield return element;
        foreach (var child in element.Children)
            foreach (var nested in Descendants(child)) yield return nested;
    }

    private sealed class Host(int width, int height) : IUiHost
    {
        public BSize ViewportSize => new(width, height);
        public double Scale => 1;
        public BRenderList CreateRenderList(int capacity = 0) => new(capacity);
        public void Invalidate(UiInvalidation invalidation) { }
        public void Present(BRenderList renderList) { }
    }
}
