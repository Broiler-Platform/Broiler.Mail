using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;

namespace Broiler.Mail.Tests;

public sealed class ComposerSenderAndSubjectTests
{
    [Fact]
    public async Task SwitchesAccountsAndGeneratedReplyRecipientsWhileProtectingEdits()
    {
        using var directory = new TestDirectory();
        var store = new JsonDraftStore(directory.File("drafts.json"));
        var first = TestDirectory.Profile() with { Signature = "First signature" };
        var second = first with { Id = AccountId.New(), EmailAddress = "second@example.test", Signature = "Second signature" };
        Guid? draftId;
        using (var model = new ComposerViewModel(store))
        {
            model.SetAccount(first);
            var original = new MailMessageBody(new(first.Id, "INBOX", 1, 1), "Original")
            {
                Composition = new() { Subject = "Plans", From = ["friend@example.test"],
                    To = [first.EmailAddress, second.EmailAddress], Cc = ["copy@example.test"], MessageId = "parent@example.test" },
            };
            Assert.True(model.StartFromMessage(original, CompositionKind.ReplyAll));
            model.Edit(model.To, "my-copy@example.test", "", model.Subject, "My reply" + model.PlainText);
            draftId = model.DraftId;
            Assert.True(await model.SaveAsync());
        }

        using var reopened = new ComposerViewModel(store, await store.LoadAsync());
        reopened.SetAccount(first);
        reopened.UseConfiguredAccounts(() => [first, second]);
        Assert.True(reopened.SelectSender(second.Id, second.EmailAddress));
        Assert.Equal(draftId, reopened.DraftId);
        Assert.Equal(second.Id, reopened.DraftAccountId);
        Assert.Equal(second.EmailAddress, reopened.FromAddress);
        Assert.Equal($"friend@example.test, {first.EmailAddress}", reopened.To);
        Assert.Equal("my-copy@example.test", reopened.Cc);
        Assert.StartsWith("My reply", reopened.PlainText);
        Assert.Contains("Second signature", reopened.PlainText);
        Assert.DoesNotContain("First signature", reopened.PlainText);
        Assert.Contains("> Original", reopened.PlainText);
        Assert.Equal("parent@example.test", reopened.BuildDraft().InReplyTo);

        reopened.Edit(reopened.To, reopened.Cc, "", reopened.Subject,
            reopened.PlainText.Replace("Second signature", "My custom sign-off"));
        Assert.True(reopened.SelectSender(first.Id, first.EmailAddress));
        Assert.Contains("My custom sign-off", reopened.PlainText);
        Assert.DoesNotContain("First signature", reopened.PlainText);
        Assert.True(await reopened.SaveAsync());
        Assert.Equal(first.Id, (await store.LoadAsync()).Draft!.Draft.AccountId);
    }

    [Fact]
    public async Task SwitchBackRestoresTheSenderEvenWhenTheInboxIsOnAnotherAccount()
    {
        var first = TestDirectory.Profile();
        var second = first with { Id = AccountId.New(), EmailAddress = "second@example.test" };
        using var model = new ComposerViewModel(new Broiler.Mail.Application.Persistence.MemoryDraftStore(libraryEnabled: true));
        using var inbox = new InboxViewModel(new TestMailReceiver(), new Broiler.UI.Standard.ImmediateUiDispatcher());
        model.SetAccount(first);
        model.UseConfiguredAccounts(() => [first, second]);
        Assert.True(model.StartNew());
        model.Edit("recipient@example.test", "", "", "Topic", "Keep this draft");
        Assert.True(model.SelectSender(second.Id, second.EmailAddress));
        var previousId = model.DraftId;
        await new CompositionCommands(model, inbox).StartNewAsync();
        Assert.True(model.CanSwitchBack);
        Assert.True(await model.SwitchBackAsync());
        Assert.Equal(previousId, model.DraftId);
        Assert.Equal(second.EmailAddress, model.FromAddress);
        Assert.Equal("Keep this draft", model.PlainText);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BlankSubjectWarningCanBeDisabledAndSenderLocksAsSubmissionBegins(bool warn)
    {
        var sender = new BlockingSender();
        var first = TestDirectory.Profile() with { SenderAliases = "alias@example.test",
            OutgoingServer = new() { Host = "smtp.example.test", Port = 465, UserName = "demo" } };
        var second = first with { Id = AccountId.New(), EmailAddress = "second@example.test" };
        using var model = new ComposerViewModel(sender: sender);
        model.SetAccount(first);
        model.UseConfiguredAccounts(() => [first, second]);
        model.SetBlankSubjectWarning(warn);
        Assert.True(model.StartNew());
        model.Edit(first.EmailAddress, "", "", "  ", "Keep this draft");
        Assert.True(model.SelectSender(second.Id, "alias@example.test"));
        if (warn)
        {
            await model.SendAsync();
            Assert.True(model.ShowsBlankSubjectConfirmation);
            Assert.False(sender.Submitting.Task.IsCompleted);
            model.DismissBlankSubjectConfirmation();
            Assert.False(model.ShowsBlankSubjectConfirmation);
            Assert.True(model.RequestBlankSubjectConfirmation());
            Assert.True(model.ApproveBlankSubject());
        }

        Task sending = model.SendAsync();
        try
        {
            var captured = await sender.Submitting.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(second.Id, captured.Account.Id);
            Assert.Equal(second.Id, captured.Draft.AccountId);
            Assert.Equal("alias@example.test", captured.Draft.FromAddress);
            Assert.False(model.SelectSender(first.Id, first.EmailAddress));
        }
        finally { sender.Finish.TrySetResult(); }
        await sending;
        Assert.False(model.SelectSender(first.Id, first.EmailAddress));
    }

    private sealed class BlockingSender : IMailSender
    {
        internal TaskCompletionSource<(AccountProfile Account, MailDraft Draft)> Submitting { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource Finish { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<SendResult> SendAsync(AccountProfile account, MailDraft draft, CancellationToken cancellationToken = default)
        {
            Submitting.TrySetResult((account, draft));
            await Finish.Task.WaitAsync(cancellationToken);
            return new(SubmissionStatus.Rejected);
        }
    }
}
