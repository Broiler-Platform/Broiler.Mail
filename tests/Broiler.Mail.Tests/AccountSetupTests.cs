using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Application.Views;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;
using Broiler.UI;
using Broiler.UI.Button.Standard;
using Broiler.UI.Edit.Standard;
using Broiler.UI.Forms.Standard;
using Broiler.UI.Label.Standard;
using Broiler.UI.Standard;

namespace Broiler.Mail.Tests;

/// <summary>UI-06: the account form exposes direct configuration and connection actions.</summary>
[Collection("UI theme")]
public sealed class AccountSetupTests
{
    private const string Secret = "synthetic-app-password";

    [Fact]
    public void FirstAccountCanBeConfiguredWithDirectActions()
    {
        using var fixture = new Fixture(profile: null);
        Assert.Equal(AccountSetupStep.SaveDetails, fixture.Model.NextStep);

        fixture.Field("Display name").Text = "Reader";
        fixture.Field("Email address").Text = "reader@example.test";
        fixture.Field("IMAP server (hostname only)").Text = "imap.example.test";
        fixture.Field("Username").Text = "reader";
        fixture.Click(fixture.Button("Save account"));
        Assert.NotNull(fixture.Model.Profile);
        Assert.Equal(AccountSetupStep.SavePassword, fixture.Model.NextStep);
        Assert.True(fixture.Tabs.SelectTab("incoming"));
        fixture.Session.RenderFrame();
        fixture.ImapPassword.Text = Secret;
        fixture.Click(fixture.Button("Save password"));
        Assert.Equal(AccountSetupStep.TestConnection, fixture.Model.NextStep);

        fixture.Click(fixture.Button("Test connection"));
        Assert.Equal(AccountSetupStep.Ready, fixture.Model.NextStep);
        Assert.DoesNotContain(fixture.AllText(), text => text.Contains(Secret, StringComparison.Ordinal));
    }

    [Fact]
    public void OneSaveStoresDetailsAndPasswordAndEnablesConnectionTest()
    {
        using var fixture = new Fixture(profile: null);
        fixture.Field("Display name").Text = "Reader";
        fixture.Field("Email address").Text = "reader@example.test";
        fixture.Field("IMAP server (hostname only)").Text = "imap.example.test";
        fixture.Field("Username").Text = "reader";
        Assert.True(fixture.ImapPassword.IsEnabled);
        fixture.ImapPassword.Text = Secret;
        fixture.Click(fixture.Button("Save account"));
        fixture.Dispatcher.DrainUntil(() => fixture.ImapPassword.Text.Length == 0);
        Assert.NotNull(fixture.Model.Profile);
        Assert.True(fixture.Model.HasPassword);
        Assert.Empty(fixture.ImapPassword.Text);
        Assert.Equal(AccountSetupStep.TestConnection, fixture.Model.NextStep);
        fixture.Click(fixture.Button("Test connection"));
        Assert.Equal(AccountSetupStep.Ready, fixture.Model.NextStep);
    }

    [Fact]
    public void VaultFailureKeepsTheSavedProfileAndTypedPasswordForRetry()
    {
        var credentials = new TestCredentialStore { FailWrites = true };
        using var fixture = new Fixture(TestDirectory.Profile(), credentials);
        fixture.Field("Display name").Text = "Updated Reader";
        fixture.ImapPassword.Text = Secret;
        fixture.Click(fixture.Button("Save account"));
        Assert.Equal("Updated Reader", fixture.Model.Profile!.DisplayName);
        Assert.Equal(Secret, fixture.ImapPassword.Text);
        var retry = fixture.Button("Save password");
        fixture.Dispatcher.DrainUntil(() => ReferenceEquals(retry, fixture.Session.FocusedElement));
        Assert.Same(retry, fixture.Session.FocusedElement);
        Assert.DoesNotContain(Secret, fixture.Model.Status);
        credentials.FailWrites = false;
        fixture.Click(fixture.Button("Save password"));
        Assert.True(fixture.Model.HasPassword);
        Assert.Empty(fixture.ImapPassword.Text);
    }

    [Theory]
    [InlineData(MailProtocol.Imap, TransportSecurity.Tls, TransportSecurity.StartTls, "993", "143")]
    [InlineData(MailProtocol.Imap, TransportSecurity.StartTls, TransportSecurity.Tls, "143", "993")]
    [InlineData(MailProtocol.Smtp, TransportSecurity.Tls, TransportSecurity.StartTls, "465", "587")]
    [InlineData(MailProtocol.Smtp, TransportSecurity.StartTls, TransportSecurity.Tls, "", "465")]
    [InlineData(MailProtocol.Imap, TransportSecurity.Tls, TransportSecurity.StartTls, "1993", "1993")]
    [InlineData(MailProtocol.Smtp, TransportSecurity.StartTls, TransportSecurity.Tls, "2525", "2525")]
    public void StandardPortsFollowTheSecurityModeAndCustomPortsAreKept(MailProtocol protocol, TransportSecurity before,
        TransportSecurity after, string text, string expected) =>
        Assert.Equal(expected, AccountProfileViewModel.PortAfterSecurityChange(text, before, after, protocol));

    [Fact]
    public async Task StoredPasswordIsDetectedWithoutExposingIt()
    {
        var credentials = new TestCredentialStore();
        var profile = TestDirectory.Profile();
        await credentials.WriteAsync(CredentialKey.For(profile, MailProtocol.Imap), Secret);
        using var fixture = new Fixture(profile, credentials);
        Assert.Equal(true, fixture.Model.HasPassword);
        Assert.Equal(AccountSetupStep.TestConnection, fixture.Model.NextStep);
        Assert.DoesNotContain(fixture.AllText(), text => text.Contains(Secret, StringComparison.Ordinal));
    }

    [Fact]
    public void EditingASavedAccountShowsUnsavedChangesUntilSaved()
    {
        using var fixture = new Fixture(TestDirectory.Profile());
        Assert.False(fixture.Model.HasUnsavedChanges);
        fixture.Field("IMAP server (hostname only)").Text = "changed.example.test";
        Assert.True(fixture.Model.HasUnsavedChanges);
        Assert.Equal(AccountSetupStep.SaveDetails, fixture.Model.NextStep);
        fixture.Field("IMAP server (hostname only)").Text = "imap.example.test";
        Assert.False(fixture.Model.HasUnsavedChanges);
    }

    [Fact]
    public async Task FailedTestReportsTheErrorAndCancellationClearsTheResult()
    {
        var credentials = new TestCredentialStore();
        var profile = TestDirectory.Profile();
        await credentials.WriteAsync(CredentialKey.For(profile, MailProtocol.Imap), Secret);
        var receiver = new TestMailReceiver { Test = _ => throw new MailConnectionException("The server rejected the sign-in.") };
        using var fixture = new Fixture(profile, credentials, receiver);

        fixture.Click(fixture.Button("Test connection"));
        Assert.Equal(ConnectionCheck.Failed, fixture.Model.ConnectionCheck);
        Assert.Contains("The server rejected the sign-in.", fixture.Model.Status);

        var pending = new TaskCompletionSource();
        receiver.Test = token => pending.Task.WaitAsync(token);
        fixture.Click(fixture.Button("Test connection"), settle: false);
        Assert.Equal(ConnectionCheck.Running, fixture.Model.ConnectionCheck);
        Assert.False(fixture.Button("Test connection").IsEnabled);
        fixture.Model.CancelConnectionTest();
        fixture.Settle();
        Assert.Equal(ConnectionCheck.NotRun, fixture.Model.ConnectionCheck);
        Assert.Null(fixture.Model.ConnectionFailure);
    }

    [Fact]
    public async Task SavingNewServerDetailsStartsTheCredentialAndTestStepsOver()
    {
        var credentials = new TestCredentialStore();
        var profile = TestDirectory.Profile();
        await credentials.WriteAsync(CredentialKey.For(profile, MailProtocol.Imap), Secret);
        using var fixture = new Fixture(profile, credentials);
        fixture.Click(fixture.Button("Test connection"));
        Assert.Equal(AccountSetupStep.Ready, fixture.Model.NextStep);

        fixture.Field("IMAP server (hostname only)").Text = "other.example.test";
        fixture.Click(fixture.Button("Save account"));
        Assert.Equal(ConnectionCheck.NotRun, fixture.Model.ConnectionCheck);
        // The password was bound to the previous server, so it has to be saved again.
        Assert.Equal(false, fixture.Model.HasPassword);
        Assert.Equal(AccountSetupStep.SavePassword, fixture.Model.NextStep);
    }

    [Fact]
    public async Task ClosingAReadyAccountReturnsToInboxWithoutReceiving()
    {
        using var directory = new TestDirectory();
        var credentials = new TestCredentialStore();
        var profile = TestDirectory.Profile();
        await credentials.WriteAsync(CredentialKey.For(profile, MailProtocol.Imap), Secret);
        int receives = 0;
        var receiver = new TestMailReceiver { Inbox = (_, _) => { receives++; return Task.FromResult(new Broiler.Mail.Core.Messages.MailInboxPage([], null)); } };
        var dispatcher = new TestQueueDispatcher();
        var model = new MailShellViewModel(
            new(new JsonAccountStore(directory.File("accounts.json")), credentials, receiver, dispatcher, profile, null),
            new(new JsonSettingsStore(directory.File("settings.json")), dispatcher, new(), null),
            new(receiver, dispatcher), new ComposerViewModel(dispatcher: dispatcher));
        using var shell = new MailShellView(model);
        using var session = new StandardUiSessionBuilder().WithDispatcher(dispatcher).Build(new Host());
        shell.Attach(session);
        Assert.True(shell.ShowView("account"));
        Assert.Equal($"Account — {profile.EmailAddress}", shell.ActiveDialog!.Title);
        dispatcher.DrainUntil(() => model.Account.HasPassword is not null);
        await model.Account.TestConnectionAsync();
        dispatcher.DrainUntil(() => !model.Account.IsBusy);
        Assert.True(shell.CloseDialog());
        dispatcher.DrainUntil(() => !model.Inbox.IsBusy);
        Assert.Equal("inbox", shell.ActiveViewId);
        Assert.Equal(0, receives);
    }

    [Fact]
    public void GeneralShowsIdentityAndSaveStaysAvailableAcrossTabs()
    {
        using var fixture = new Fixture(profile: null);
        Assert.Equal("general", fixture.Tabs.SelectedTab?.Id);
        var general = fixture.Tabs.SelectedTab!.Content!;
        Assert.True(fixture.Field("Display name").IsDescendantOf(general));
        Assert.True(fixture.Field("Email address").IsDescendantOf(general));
        Assert.Contains(Descendants(general), item => item.AccessibleName == "Account signature");
        Assert.False(fixture.Button("Save account").IsDescendantOf(general));
        Assert.DoesNotContain(Descendants(general).OfType<FormSection>(), section => section.GetSemanticNode().Name == "Account setup");
        Assert.DoesNotContain(Descendants(fixture.Tabs.Parent!).OfType<StandardButton>(), button => button.Text.StartsWith("Next:", StringComparison.Ordinal));
        Assert.True(fixture.Tabs.SelectTab("incoming"));
        fixture.Session.RenderFrame();
        Assert.True(fixture.Button("Save account").CanFocus);
        Assert.False(fixture.Field("Email address").CanFocus);
    }

    [Fact]
    public void IdentityValidationReturnsToGeneralAndFocusesTheInvalidField()
    {
        using var fixture = new Fixture(TestDirectory.Profile());
        var email = fixture.Field("Email address");
        email.Text = "invalid";
        Assert.True(fixture.Tabs.SelectTab("incoming"));
        fixture.Click(fixture.Button("Save account"));

        Assert.Equal("EmailAddress", fixture.Model.ValidationField);
        Assert.Equal("general", fixture.Tabs.SelectedTab?.Id);
        Assert.Same(email, fixture.Session.FocusedElement);
    }

    private static IEnumerable<UiElement> Descendants(UiElement root)
    {
        yield return root;
        foreach (var child in root.Children)
            foreach (var item in Descendants(child)) yield return item;
    }

    private sealed class Fixture : IDisposable
    {
        private readonly TestDirectory _directory = new();
        private readonly FormSurface _form;

        public Fixture(AccountProfile? profile, TestCredentialStore? credentials = null, TestMailReceiver? receiver = null)
        {
            Dispatcher = new TestQueueDispatcher();
            Model = new AccountProfileViewModel(new JsonAccountStore(_directory.File("accounts.json")), credentials ?? new TestCredentialStore(),
                receiver ?? new TestMailReceiver(), Dispatcher, profile, null);
            _form = (FormSurface)new AccountProfileView(Model).CreateContent();
            Session = new StandardUiSessionBuilder().WithDispatcher(Dispatcher).Build(new Host());
            Session.AddRoot(_form);
            Dispatcher.DrainUntil(() => Model.HasPassword is not null || Model.Profile is null);
            Session.RenderFrame();
        }

        public TestQueueDispatcher Dispatcher { get; }
        public AccountProfileViewModel Model { get; }
        public UiSession Session { get; }
        public StandardEdit ImapPassword => Field("Password / app password");
        public Broiler.UI.TabView.Standard.StandardTabView Tabs => Descendants(_form).OfType<Broiler.UI.TabView.Standard.StandardTabView>().Single();
        public StandardEdit Field(string label) => (StandardEdit)Descendants(_form).OfType<StandardLabel>().Single(item => item.Text == label).Target!;
        public StandardButton Button(string text) => Descendants(_form).OfType<StandardButton>().Single(button => button.Text == text);
        public IEnumerable<string> AllText() => Descendants(_form).OfType<StandardLabel>().Select(label => label.Text).Append(Model.Status);

        public void Click(StandardButton button, bool settle = true)
        {
            button.Click();
            if (settle) Settle();
        }

        public void Settle()
        {
            Dispatcher.DrainUntil(() => !Model.IsBusy && Model.HasPassword is not null);
            Session.RenderFrame();
        }

        public void Dispose()
        {
            Session.Dispose();
            _form.Dispose();
            _directory.Dispose();
        }
    }

    private sealed class Host : IUiHost
    {
        public BSize ViewportSize => new(1000, 800);
        public double Scale => 1;
        public BRenderList CreateRenderList(int capacity = 0) => new(capacity);
        public void Invalidate(UiInvalidation invalidation) { }
        public void Present(BRenderList renderList) { }
    }
}
